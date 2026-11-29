(function () {
  const root = document.documentElement;
  const KEY_CONTRAST = 'helpdesk.a11y.contrast';
  const KEY_LARGE_TEXT = 'helpdesk.a11y.largeText';

  function applyPreferences() {
    const contrast = localStorage.getItem(KEY_CONTRAST) === '1';
    const largeText = localStorage.getItem(KEY_LARGE_TEXT) === '1';

    root.classList.toggle('high-contrast', contrast);
    root.classList.toggle('large-text', largeText);

    const btnContrast = document.getElementById('a11y-contrast');
    const btnText = document.getElementById('a11y-text');
    if (btnContrast) btnContrast.setAttribute('aria-pressed', String(contrast));
    if (btnText) btnText.setAttribute('aria-pressed', String(largeText));
  }

  applyPreferences();

  document.addEventListener('DOMContentLoaded', function () {
    applyPreferences();

    const btnContrast = document.getElementById('a11y-contrast');
    const btnText = document.getElementById('a11y-text');
    const btnReset = document.getElementById('a11y-reset');

    if (btnContrast) {
      btnContrast.addEventListener('click', function () {
        const next = localStorage.getItem(KEY_CONTRAST) !== '1';
        localStorage.setItem(KEY_CONTRAST, next ? '1' : '0');
        applyPreferences();
      });
    }

    if (btnText) {
      btnText.addEventListener('click', function () {
        const next = localStorage.getItem(KEY_LARGE_TEXT) !== '1';
        localStorage.setItem(KEY_LARGE_TEXT, next ? '1' : '0');
        applyPreferences();
      });
    }

    if (btnReset) {
      btnReset.addEventListener('click', function () {
        localStorage.removeItem(KEY_CONTRAST);
        localStorage.removeItem(KEY_LARGE_TEXT);
        applyPreferences();
      });
    }
  });
})();
