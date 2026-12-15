// Run with Orca eval on the dynamic / priority / heap demo, after each build.
// Pass this file's content as the --expression argument (desktop and mobile).
// A reveal gate, stale detail, or history extending past the current step must fail.
(() => {
    const get = selector => document.querySelector(selector);
    const assert = (condition, message) => { if (!condition) throw new Error(message); };
    const visible = element => element.checkVisibility();
    const viewer = get('#step-viewer');
    const toggle = get('#step-toggle');
    if (!viewer.hidden) toggle.click();
    toggle.click();
    const check = (minute, selected, historyCount) => {
        const detail = get('[data-step]:not([hidden])');
        assert(visible(detail) && detail.querySelector('h3').textContent === `Phút ${minute}`, `Wrong minute: ${minute}`);
        const decision = detail.querySelector('h4');
        assert(visible(decision) && decision.textContent === selected, `Decision must be visible immediately: ${selected}`);
        assert(visible(detail.querySelector('.step-outcome')), 'Interval must be visible immediately');
        assert(get('#step-history-track').children.length === historyCount, `History must end at current step: ${historyCount}`);
        assert([...document.querySelectorAll('[data-overview]')].every(el => !visible(el)), 'Overview must not expose future results');
    };
    check(0, 'Chọn đơn A', 1);
    assert(get('#step-previous').disabled && !get('#step-next').disabled, 'Only previous is disabled on first step');
    get('#step-next').click();
    check(5, 'Chọn đơn C', 2);
    assert([...get('[data-step]:not([hidden])').querySelectorAll('.step-waiting [data-order-id]')].map(el => el.dataset.orderId).join() === 'B,C', 'Minute 5 waiting set is B,C');
    get('#step-next').click();
    get('#step-next').click();
    check(11, 'Bàn rảnh', 4);
    assert(get('[data-step]:not([hidden]) .step-outcome').textContent.includes('11–15'), 'Idle interval is 11–15');
    get('#step-next').click();
    check(15, 'Chọn đơn D', 5);
    assert(get('[data-step]:not([hidden])').textContent.includes('mã đơn'), 'D/E tie explains order id');
    const key = value => viewer.dispatchEvent(new KeyboardEvent('keydown', { key: value, bubbles: true, cancelable: true }));
    key('ArrowLeft'); check(11, 'Bàn rảnh', 4);
    key('ArrowRight'); check(15, 'Chọn đơn D', 5);
    key('End'); check(19, 'Chọn đơn E', 6);
    assert(get('#step-next').disabled, 'Next disabled at last step');
    key('Home'); check(0, 'Chọn đơn A', 1);
    key('Escape');
    assert(viewer.hidden && document.activeElement === toggle, 'Escape closes and restores toggle focus');
    assert([...document.querySelectorAll('[data-overview]')].every(visible), 'Close restores full overview');
    toggle.click(); check(0, 'Chọn đơn A', 1);
    assert(document.activeElement === viewer, 'Open focuses viewer');
    return 'PASS: immediate decisions, waiting set, idle, tie, prefix history, navigation, keyboard, close/reopen';
})();
