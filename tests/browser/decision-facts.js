// Run via Orca eval after navigating to an executed demo configuration.
// Covers every step on either dataset, all strategies, heap/linear, desktop/mobile.
(() => {
    const get = selector => document.querySelector(selector);
    const assert = (ok, message) => { if (!ok) throw new Error(message); };
    const query = new URL(location.href).searchParams;
    const dataset = query.get('dataset') || 'dynamic';
    const strategy = query.get('strategy') || 'priority';
    const heap = (query.get('method') || 'heap') === 'heap';
    const expected = {
        dynamic: {
            priority: [5, 'C có mức ưu tiên 1, cao hơn mức 3 của B.'],
            fifo: [5, 'B đến ở phút 1, sớm hơn C ở phút 2.'],
            spt: [5, 'B cần 2 phút đóng gói, ngắn hơn 4 phút của C.'],
            edd: [5, 'C có hạn hoàn thành ở phút 9, sớm hơn phút 12 của B.']
        },
        static: {
            priority: [0, 'B có mức ưu tiên 1, cao hơn mức 2 của D.'],
            fifo: [0, 'A và B cùng đến ở phút 0. Chọn A trước theo thứ tự mã đơn.'],
            spt: [0, 'C cần 2 phút đóng gói, ngắn hơn 4 phút của B.'],
            edd: [0, 'D có hạn hoàn thành ở phút 6, sớm hơn phút 10 của B.']
        }
    }[dataset][strategy];
    const viewer = get('#step-viewer');
    if (viewer.hidden) get('#step-toggle').click();
    viewer.dispatchEvent(new KeyboardEvent('keydown', { key: 'Home', bubbles: true }));
    const steps = [];
    do {
        const detail = get('[data-step]:not([hidden])');
        const decision = detail.querySelector('.step-decision');
        const [heading, reason, outcome] = decision.children;
        assert(reason.tagName === 'P' && outcome.classList.contains('step-outcome'), 'Selection, reason, outcome must be consecutive');
        assert(reason.checkVisibility() && outcome.checkVisibility(), 'Reason and status visible immediately');
        if (heading.textContent.startsWith('Chọn đơn ')) {
            const id = heading.textContent.slice('Chọn đơn '.length);
            assert(outcome.textContent.startsWith(`${id} được xử lý từ phút ${detail.dataset.stepStart} đến phút ${detail.dataset.stepFinish}.`), 'Actual selected interval');
            assert(Boolean(detail.querySelector('.heap-tree')) === heap, 'Tree belongs only to heap runs');
        }
        if (+detail.dataset.stepStart === expected[0]) assert(reason.textContent === expected[1], `Wrong ${strategy} facts: ${reason.textContent}`);
        if (dataset === 'dynamic' && strategy === 'fifo' && detail.dataset.stepStart === '15')
            assert(reason.textContent === 'D và E cùng đến ở phút 15. Chọn D trước theo thứ tự mã đơn.', 'FIFO ID tie uses only arrival');
        assert(document.documentElement.scrollWidth <= innerWidth, 'No horizontal page overflow');
        steps.push({ minute: detail.dataset.stepStart, selection: heading.textContent, reason: reason.textContent, outcome: outcome.textContent.trim() });
        if (get('#step-next').disabled) break;
        get('#step-next').click();
    } while (steps.length < 20);
    assert(steps.length === (dataset === 'dynamic' ? 6 : 4), 'Every actual step visited');
    return { result: 'PASS', dataset, strategy, heap, viewport: [innerWidth, innerHeight], steps };
})();
