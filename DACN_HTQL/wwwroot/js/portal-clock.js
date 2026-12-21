/*
 * portal-clock.js — Đồng hồ Odometer thời gian thực đồng bộ giờ máy chủ
 */
(function () {
    'use strict';

    var root = document.querySelector('.portal-datetime');
    if (!root) return;

    var dateEl = document.getElementById('portalDate');
    var digits = Array.prototype.slice.call(root.querySelectorAll('.clock-digit'));
    if (digits.length !== 6) return;

    var serverStr = root.getAttribute('data-server-time');
    var parsedServer = serverStr ? new Date(serverStr) : new Date();
    var offsetMs = isNaN(parsedServer.getTime()) ? 0 : (parsedServer.getTime() - Date.now());

    function pad2(n) { return n < 10 ? '0' + n : String(n); }
    function formatDate(d) {
        return pad2(d.getDate()) + '/' + pad2(d.getMonth() + 1) + '/' + d.getFullYear();
    }

    function updateDigit(el, nextVal, immediate) {
        var oldVal = el.getAttribute('data-val');
        if (!immediate && oldVal === nextVal) return;

        var reel = el.querySelector('.clock-reel');
        if (!reel) return;
        clearTimeout(el._wrapTimer);

        var nextN = parseInt(nextVal, 10);
        el.setAttribute('data-val', nextVal);

        if (immediate) {
            reel.classList.add('no-anim');
            reel.style.transform = 'translateY(calc(' + nextN + ' * -1 * var(--digit-h)))';
            void reel.offsetWidth;
            reel.classList.remove('no-anim');
            return;
        }

        var oldN = parseInt(oldVal, 10);
        if (oldN === 9 && nextN === 0) {
            reel.classList.remove('no-anim');
            reel.style.transform = 'translateY(calc(10 * -1 * var(--digit-h)))';
            el._wrapTimer = setTimeout(function () {
                reel.classList.add('no-anim');
                reel.style.transform = 'translateY(0)';
                void reel.offsetWidth;
                reel.classList.remove('no-anim');
            }, 430);
        } else {
            reel.classList.remove('no-anim');
            reel.style.transform = 'translateY(calc(' + nextN + ' * -1 * var(--digit-h)))';
        }
    }

    var lastDateStr = dateEl ? dateEl.textContent.trim() : '';

    function tick(immediate) {
        var now = new Date(Date.now() + offsetMs);
        var str = pad2(now.getHours()) + pad2(now.getMinutes()) + pad2(now.getSeconds());

        for (var i = 0; i < 6; i++) {
            updateDigit(digits[i], str.charAt(i), immediate);
        }

        if (dateEl) {
            var dateStr = formatDate(now);
            if (dateStr !== lastDateStr) {
                dateEl.textContent = dateStr;
                lastDateStr = dateStr;
            }
        }
    }

    tick(true);
    var timerId = null;
    function scheduleNext() {
        var nowMs = Date.now() + offsetMs;
        var delay = 1000 - (nowMs % 1000) + 15;
        timerId = setTimeout(function () {
            tick(false);
            scheduleNext();
        }, delay);
    }
    scheduleNext();

    document.addEventListener('visibilitychange', function () {
        if (!document.hidden) {
            clearTimeout(timerId);
            tick(true);
            scheduleNext();
        }
    });
})();
