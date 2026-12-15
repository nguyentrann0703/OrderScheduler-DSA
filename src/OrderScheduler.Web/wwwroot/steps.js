// Navigation only: decisions and waiting sets are rendered from C# ScheduleResult.
(() => {
    const viewer = document.querySelector('#step-viewer');
    const toggle = document.querySelector('#step-toggle');
    const previous = document.querySelector('#step-previous');
    const next = document.querySelector('#step-next');
    const position = document.querySelector('#step-position');
    const steps = [...viewer.querySelectorAll('[data-step]')];
    const segments = [...document.querySelectorAll('[data-step-segment]')];
    let current = 0;
    const render = () => {
        steps.forEach((step, index) => { step.hidden = index !== current; });
        segments.forEach((segment, index) => {
            const active = !viewer.hidden && index === current;
            segment.classList.toggle('step-current', active);
            if (active) segment.setAttribute('aria-current', 'step');
            else segment.removeAttribute('aria-current');
        });
        previous.disabled = current === 0;
        next.disabled = current === steps.length - 1;
        position.textContent = `Bước ${current + 1} / ${steps.length} · ${steps[current].dataset.stepTitle}`;
    };
    const move = index => {
        current = Math.max(0, Math.min(steps.length - 1, index));
        render();
    };
    const setOpen = open => {
        viewer.hidden = !open;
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
    render();
})();
