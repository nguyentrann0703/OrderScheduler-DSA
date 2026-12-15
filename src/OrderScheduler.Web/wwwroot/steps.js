// Reveal/navigation only: all decisions and waiting sets come from C# ScheduleResult.
(() => {
    const viewer = document.querySelector('#step-viewer');
    const initialOpen = !viewer.hidden;
    const modeInput = document.querySelector('#step-mode');
    const toggle = document.querySelector('#step-toggle');
    const previous = document.querySelector('#step-previous');
    const next = document.querySelector('#step-next');
    const reveal = document.querySelector('#step-reveal');
    const position = document.querySelector('#step-position');
    const feedback = document.querySelector('#step-feedback');
    const history = document.querySelector('#step-history-track');
    const empty = document.querySelector('#step-history-empty');
    const overview = [...document.querySelectorAll('[data-overview]')];
    const steps = [...viewer.querySelectorAll('[data-step]')];
    const segments = [...document.querySelectorAll('[data-step-segment]')];
    const opened = new Set();
    let current = 0;
    const render = () => {
        const disclosed = opened.has(current);
        steps.forEach((step, index) => {
            step.hidden = index !== current;
            step.querySelector('.step-answer').hidden = !opened.has(index);
        });
        previous.disabled = current === 0;
        next.disabled = !disclosed || current === steps.length - 1;
        reveal.hidden = disclosed;
        position.textContent = `Bước ${current + 1} · Phút ${steps[current].dataset.stepStart}`;
        feedback.textContent = disclosed
            ? (current === steps.length - 1 ? 'Đã mở bước cuối.' : 'Đã mở đáp án. Có thể tiến tới bước tiếp theo.')
            : 'Tự suy luận rồi bấm Hiện đáp án.';
        // Rebuild from the visible prefix; original widths/axis encode the final time.
        const visible = segments.filter((_, index) => index <= current && opened.has(index));
        const duration = visible.reduce((sum, segment) => {
            const step = steps[Number(segment.dataset.stepSegment)];
            return sum + Number(step.dataset.stepFinish) - Number(step.dataset.stepStart);
        }, 0);
        history.replaceChildren(...visible.map(segment => {
            const index = Number(segment.dataset.stepSegment);
            const step = steps[index];
            const clone = segment.cloneNode(true);
            clone.removeAttribute('data-step-segment');
            clone.classList.remove('order-linked');
            clone.style.width = `${100 * (Number(step.dataset.stepFinish) - Number(step.dataset.stepStart)) / duration}%`;
            clone.classList.toggle('step-current', index === current);
            if (index === current) clone.setAttribute('aria-current', 'step');
            return clone;
        }));
        history.hidden = visible.length === 0;
        empty.hidden = visible.length > 0;
    };
    const move = index => {
        // Every forward path (including keyboard) stops at the first unopened step.
        if (index > current && !opened.has(current)) return;
        current = Math.max(0, Math.min(steps.length - 1, index));
        render();
        // Moving hides the previous detail; keep keyboard focus on a visible control.
        viewer.focus({ preventScroll: true });
    };
    const setOpen = open => {
        current = 0;
        opened.clear();
        viewer.hidden = !open;
        modeInput.disabled = !open;
        const url = new URL(location.href);
        if (open) url.searchParams.set('steps', '1');
        else url.searchParams.delete('steps');
        window.history.replaceState(null, '', url);
        overview.forEach(element => { element.hidden = open; });
        toggle.setAttribute('aria-expanded', String(open));
        toggle.textContent = open ? 'Đóng từng bước' : 'Từng bước';
        render();
        (open ? viewer : toggle).focus({ preventScroll: true });
    };
    toggle.addEventListener('click', () => setOpen(viewer.hidden));
    previous.addEventListener('click', () => move(current - 1));
    next.addEventListener('click', () => move(current + 1));
    reveal.addEventListener('click', () => {
        opened.add(current);
        render();
        viewer.focus({ preventScroll: true });
    });
    viewer.addEventListener('keydown', event => {
        if (event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
        switch (event.key) {
            case 'ArrowLeft': move(current - 1); break;
            case 'ArrowRight': move(current + 1); break;
            case 'Home': move(0); break;
            case 'End': move(opened.size ? Math.max(...opened) : 0); break;
            case 'Escape': setOpen(false); break;
            default: return;
        }
        event.preventDefault();
    });
    if (initialOpen) setOpen(true);
    else render();
})();
