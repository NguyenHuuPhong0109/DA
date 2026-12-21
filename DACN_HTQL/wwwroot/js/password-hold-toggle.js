/*
 * Nhấn giữ biểu tượng con mắt để hiện mật khẩu — áp dụng cho mọi input[type="password"].
 * - Nhấn giữ (chuột / cảm ứng / phím Space-Enter): hiện mật khẩu.
 * - Thả tay, kéo ra ngoài nút, mất focus, đổi tab, hủy cảm ứng: ẩn lại ngay.
 */
(function () {
    'use strict';

    var ICON_OFF = '<svg class="pw-toggle__off" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M3 3l18 18"/><path d="M10.6 6.1A10.9 10.9 0 0 1 12 6c5 0 8.5 4 10 6-.7 1-1.8 2.3-3.2 3.4"/><path d="M6.6 6.7C4.6 8 3.1 10 2 12c1.5 2 5 6 10 6 1.5 0 2.9-.4 4.1-.9"/><path d="M9.9 9.9a3 3 0 0 0 4.2 4.2"/></svg>';
    var ICON_ON = '<svg class="pw-toggle__on" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M2 12c1.5-2 5-6 10-6s8.5 4 10 6c-1.5 2-5 6-10 6S3.5 14 2 12z"/><circle cx="12" cy="12" r="3"/></svg>';

    var activeBtn = null; // nút đang được nhấn giữ

    function show(btn) {
        var input = btn._input;
        if (!input || input.type === 'text') { activeBtn = btn; return; }
        var s = null, e = null, focused = document.activeElement === input;
        try { s = input.selectionStart; e = input.selectionEnd; } catch (_) { }
        input.type = 'text';
        if (focused && s !== null) { try { input.setSelectionRange(s, e); } catch (_) { } }
        btn.classList.add('is-active');
        btn.setAttribute('aria-pressed', 'true');
        activeBtn = btn;
    }

    function hide(btn) {
        btn = btn || activeBtn;
        if (!btn) return;
        var input = btn._input;
        if (input && input.type !== 'password') {
            var s = null, e = null, focused = document.activeElement === input;
            try { s = input.selectionStart; e = input.selectionEnd; } catch (_) { }
            input.type = 'password';
            if (focused && s !== null) { try { input.setSelectionRange(s, e); } catch (_) { } }
        }
        btn.classList.remove('is-active');
        btn.setAttribute('aria-pressed', 'false');
        if (activeBtn === btn) activeBtn = null;
    }

    function inside(btn, x, y) {
        var r = btn.getBoundingClientRect(), m = 6; // dung sai nhỏ cho ngón tay
        return x >= r.left - m && x <= r.right + m && y >= r.top - m && y <= r.bottom + m;
    }

    function enhance(input) {
        if (input.dataset.pwHold === '1') return;
        input.dataset.pwHold = '1';

        var wrap = document.createElement('div');
        wrap.className = 'pw-field';
        input.parentNode.insertBefore(wrap, input);
        wrap.appendChild(input);

        var btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'pw-toggle';
        btn.tabIndex = -1; // không chen vào thứ tự Tab; vẫn dùng được bằng chuột/cảm ứng
        btn.setAttribute('aria-label', 'Nhấn giữ để hiện mật khẩu');
        btn.setAttribute('title', 'Nhấn giữ để hiện mật khẩu');
        btn.setAttribute('aria-pressed', 'false');
        btn.innerHTML = ICON_OFF + ICON_ON;
        btn._input = input;
        wrap.appendChild(btn);

        var start = function (ev) {
            if (ev.cancelable) ev.preventDefault(); // giữ nguyên focus/caret của ô nhập, chặn chọn chữ
            show(btn);
        };
        var stop = function () { hide(btn); };

        if (window.PointerEvent) {
            btn.addEventListener('pointerdown', function (ev) {
                if (ev.pointerType === 'mouse' && ev.button !== 0) return;
                start(ev);
            });
            btn.addEventListener('pointerup', stop);
            btn.addEventListener('pointerleave', stop);
            btn.addEventListener('pointercancel', stop);
        } else {
            btn.addEventListener('mousedown', start);
            btn.addEventListener('mouseup', stop);
            btn.addEventListener('mouseleave', stop);
            btn.addEventListener('touchstart', start, { passive: false });
            btn.addEventListener('touchend', stop);
            btn.addEventListener('touchcancel', stop);
        }
        btn.addEventListener('contextmenu', function (ev) { ev.preventDefault(); });
        btn.addEventListener('dragstart', function (ev) { ev.preventDefault(); });
        btn.addEventListener('blur', stop);
        input.addEventListener('blur', function () { if (activeBtn === btn) hide(btn); });

        // Bàn phím: giữ Space/Enter khi nút đang focus
        btn.addEventListener('keydown', function (ev) {
            if (ev.key === ' ' || ev.key === 'Enter') { ev.preventDefault(); show(btn); }
        });
        btn.addEventListener('keyup', function (ev) {
            if (ev.key === ' ' || ev.key === 'Enter') hide(btn);
        });

        // Đảm bảo luôn ẩn trước khi submit form (tránh gửi/ghi nhớ ở dạng text)
        if (input.form) input.form.addEventListener('submit', function () { hide(btn); });
    }

    function scan(root) {
        var list = (root.querySelectorAll ? root.querySelectorAll('input[type="password"]') : []);
        for (var i = 0; i < list.length; i++) enhance(list[i]);
    }

    // Kéo chuột/ngón tay ra ngoài nút khi đang giữ → ẩn lại ngay (cảm ứng được giữ capture ngầm nên cần kiểm tra thủ công)
    window.addEventListener('pointermove', function (ev) {
        if (activeBtn && !inside(activeBtn, ev.clientX, ev.clientY)) hide(activeBtn);
    }, { passive: true });
    ['pointerup', 'pointercancel', 'mouseup', 'touchend', 'touchcancel', 'blur', 'dragend'].forEach(function (t) {
        window.addEventListener(t, function () { hide(); }, true);
    });
    document.addEventListener('visibilitychange', function () { if (document.hidden) hide(); });

    function init() {
        scan(document);
        if (window.MutationObserver) {
            new MutationObserver(function (muts) {
                muts.forEach(function (m) {
                    m.addedNodes.forEach(function (n) {
                        if (n.nodeType !== 1) return;
                        if (n.matches && n.matches('input[type="password"]')) enhance(n);
                        else scan(n);
                    });
                });
            }).observe(document.body, { childList: true, subtree: true });
        }
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
    else init();
})();
