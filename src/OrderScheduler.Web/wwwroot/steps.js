// Navigation only: all decisions and waiting sets come from C# ScheduleResult.
(() => {
    const viewer = document.querySelector('#step-viewer');
    const initialOpen = !viewer.hidden;
    const modeInput = document.querySelector('#step-mode');
    const toggle = document.querySelector('#step-toggle');
    const previous = document.querySelector('#step-previous');
    const next = document.querySelector('#step-next');
    const position = document.querySelector('#step-position');
    const history = document.querySelector('#step-history-track');
    const overview = [...document.querySelectorAll('[data-overview]')];
    const steps = [...viewer.querySelectorAll('[data-step]')];
    const segments = [...document.querySelectorAll('[data-step-segment]')];
    let current = 0;
    const render = () => {
        steps.forEach((step, index) => {
            step.hidden = index !== current;
        });
        previous.disabled = current === 0;
        next.disabled = current === steps.length - 1;
        position.textContent = `Bước ${current + 1} · Phút ${steps[current].dataset.stepStart}`;
        // Rebuild from the visible prefix; original widths/axis encode the final time.
        const visible = segments.filter(segment => Number(segment.dataset.stepSegment) <= current);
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
    };
    const move = index => {
        current = Math.max(0, Math.min(steps.length - 1, index));
        render();
        // Moving hides the previous detail; keep keyboard focus on a visible control.
        viewer.focus({ preventScroll: true });
    };
    const setOpen = open => {
        current = 0;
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
    viewer.addEventListener('keydown', event => {
        if (event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
        switch (event.key) {
            case 'ArrowLeft': move(current - 1); break;
            case 'ArrowRight': move(current + 1); break;
            case 'Home': move(0); break;
            case 'End': move(steps.length - 1); break;
            case 'Escape': setOpen(false); break;
            default: return;
        }
        event.preventDefault();
    });
    if (initialOpen) setOpen(true);
    else render();
})();
