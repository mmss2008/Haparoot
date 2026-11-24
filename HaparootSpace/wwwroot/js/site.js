// Haparoot — small progressive enhancements. Every feature also works without JavaScript.
(function () {
  'use strict';

  var $ = function (sel, root) { return (root || document).querySelector(sel); };
  var $$ = function (sel, root) { return Array.prototype.slice.call((root || document).querySelectorAll(sel)); };
  var faDigits = function (n) { return String(n).replace(/\d/g, function (d) { return '۰۱۲۳۴۵۶۷۸۹'[d]; }); };

  /* ---------- Toast ---------- */
  var toastTimer;
  function toast(msg) {
    var el = $('#toast');
    if (!el || !msg) return;
    el.textContent = msg;               // textContent: never interpreted as HTML
    el.classList.add('show');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(function () { el.classList.remove('show'); }, 2600);
  }
  window.hpToast = toast;

  /* ---------- Flower menu ("more" panel) ---------- */
  var moreWrap = $('#moreWrap');
  var moreBtn = $('#moreBtn');
  if (moreWrap && moreBtn) {
    moreBtn.addEventListener('click', function (e) {
      e.stopPropagation();
      var open = moreWrap.classList.toggle('open');
      moreBtn.setAttribute('aria-expanded', open ? 'true' : 'false');
    });
    document.addEventListener('click', function (e) {
      if (!moreWrap.contains(e.target)) {
        moreWrap.classList.remove('open');
        moreBtn.setAttribute('aria-expanded', 'false');
      }
    });
    document.addEventListener('keydown', function (e) {
      if (e.key === 'Escape') { moreWrap.classList.remove('open'); moreBtn.setAttribute('aria-expanded', 'false'); }
    });
    $$('.more-head[data-toggle]').forEach(function (head) {
      head.addEventListener('click', function () {
        var section = head.closest('.more-section');
        var was = section.classList.contains('expanded');
        $$('.more-section').forEach(function (s) { s.classList.remove('expanded'); });
        if (!was) section.classList.add('expanded');
        head.setAttribute('aria-expanded', was ? 'false' : 'true');
      });
    });
  }

  /* ---------- Scroll reveal ---------- */
  var reveals = $$('.reveal');
  if ('IntersectionObserver' in window && reveals.length) {
    var io = new IntersectionObserver(function (entries) {
      entries.forEach(function (entry) {
        if (entry.isIntersecting) { entry.target.classList.add('in'); io.unobserve(entry.target); }
      });
    }, { threshold: 0.12, rootMargin: '0px 0px -40px 0px' });
    reveals.forEach(function (el, i) {
      if (!el.style.getPropertyValue('--d')) el.style.setProperty('--d', ((i % 4) * 0.08) + 's');
      io.observe(el);
    });
  } else {
    reveals.forEach(function (el) { el.classList.add('in'); });
  }

  /* ---------- Quantity steppers ---------- */
  $$('[data-qty]').forEach(function (box) {
    var input = $('input', box);
    $$('button[data-step]', box).forEach(function (btn) {
      btn.addEventListener('click', function () {
        var min = parseInt(input.min || '1', 10), max = parseInt(input.max || '20', 10);
        var v = (parseInt(input.value, 10) || min) + parseInt(btn.dataset.step, 10);
        input.value = Math.max(min, Math.min(max, v));
        if (box.dataset.autosubmit !== undefined) box.closest('form').requestSubmit();
      });
    });
  });

  /* ---------- Add to cart without leaving the page ---------- */
  function setBadge(count) {
    var badge = $('#cartBadge');
    if (!badge) return;
    badge.dataset.count = count;
    badge.textContent = count > 0 ? faDigits(count) : '';
    badge.classList.remove('bump'); void badge.offsetWidth; badge.classList.add('bump');
  }

  $$('form[data-ajax-cart]').forEach(function (form) {
    form.addEventListener('submit', function (e) {
      if (!window.fetch || !window.FormData) return;
      e.preventDefault();
      var btn = $('button[type=submit]', form);
      if (btn) btn.disabled = true;
      fetch(form.action, {
        method: 'POST',
        body: new FormData(form),
        headers: { 'X-Requested-With': 'fetch', 'Accept': 'application/json' },
        credentials: 'same-origin'
      }).then(function (r) {
        if (r.status === 401) {
          return r.json().then(function (d) {
            var url = d && typeof d.login === 'string' && d.login.charAt(0) === '/' && d.login.charAt(1) !== '/' ? d.login : '/login';
            window.location.href = url; // only same-site paths are followed
            return null;
          });
        }
        if (r.status === 429) { toast('یه کم یواش‌تر! چند لحظه دیگه دوباره امتحان کن.'); return null; }
        return r.json();
      }).then(function (data) {
        if (!data) return;
        toast(data.message);
        if (data.ok) {
          setBadge(data.count);
          if (btn) { btn.classList.remove('done'); void btn.offsetWidth; btn.classList.add('done'); }
        }
      }).catch(function () {
        toast('ارتباط برقرار نشد، دوباره امتحان کن.');
      }).finally(function () {
        if (btn) btn.disabled = false;
      });
    });
  });

  /* ---------- Confirm dangerous actions ---------- */
  $$('form[data-confirm]').forEach(function (form) {
    form.addEventListener('submit', function (e) {
      if (!window.confirm(form.dataset.confirm)) e.preventDefault();
    });
  });

  /* ---------- Prevent double submit ---------- */
  $$('form:not([data-ajax-cart])').forEach(function (form) {
    form.addEventListener('submit', function (e) {
      setTimeout(function () {
        if (e.defaultPrevented) return; // cancelled by confirm() or client-side validation
        $$('button[type=submit]', form).forEach(function (b) { b.disabled = true; });
      }, 0);
    });
  });
  window.addEventListener('pageshow', function () {
    $$('button[type=submit]').forEach(function (b) { b.disabled = false; });
  });

  /* ---------- OTP resend countdown ---------- */
  var countdown = $('[data-countdown]');
  if (countdown) {
    var left = parseInt(countdown.dataset.countdown, 10) || 0;
    var target = $('#' + countdown.dataset.target);
    var tick = function () {
      if (left <= 0) {
        countdown.textContent = '';
        if (target) target.disabled = false;
        return;
      }
      if (target) target.disabled = true;
      countdown.textContent = '(' + faDigits(left) + ' ثانیه)';
      left -= 1;
      setTimeout(tick, 1000);
    };
    tick();
  }

  /* ---------- Profile tabs ---------- */
  $$('[role=tab][data-panel]').forEach(function (tab) {
    tab.addEventListener('click', function () {
      $$('[role=tab][data-panel]').forEach(function (t) { t.setAttribute('aria-selected', 'false'); });
      $$('.panel').forEach(function (p) { p.hidden = true; });
      tab.setAttribute('aria-selected', 'true');
      var panel = document.getElementById(tab.dataset.panel);
      if (panel) panel.hidden = false;
    });
  });

  /* ---------- Server flash message as toast ---------- */
  var flash = $('[data-toast]');
  if (flash) toast(flash.dataset.toast);

  /* ---------- Shop filter chips ---------- */
  $$('[data-filter-chip]').forEach(function (chip) {
    chip.addEventListener('click', function () {
      var on = chip.classList.toggle('on');
      var key = chip.dataset.filterChip;
      $$('[data-tags]').forEach(function (card) {
        if (!on) { card.hidden = false; return; }
        card.hidden = card.dataset.tags.split(' ').indexOf(key) === -1;
      });
      $$('[data-filter-chip]').forEach(function (c) { if (c !== chip) c.classList.remove('on'); });
    });
  });
})();
