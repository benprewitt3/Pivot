(function () {
  function hook(modal) {
    document.body.style.margin = '0';
    document.body.style.padding = '0';
    document.body.style.overflow = 'hidden';
    [...document.body.children].forEach(el => {
      if (el !== modal) el.style.display = 'none';
    });
    const header = modal.querySelector('#alphanso-header');
    if (header) {
      while (modal.firstElementChild && modal.firstElementChild !== header) {
        modal.removeChild(modal.firstElementChild);
      }
    }
    modal.style.position = 'fixed';
    modal.style.top = '0';
    modal.style.left = '0';
    modal.style.right = '0';
    modal.style.bottom = '0';
    modal.style.width = '100%';
    modal.style.height = '100%';
    modal.style.maxHeight = '100%';
    modal.style.margin = '0';
    modal.style.padding = '0';
    modal.style.borderRadius = '0';
    modal.style.boxShadow = 'none';
    modal.style.background = 'white';
  }

  function tryHook() {
    const modal = document.querySelector('#alphanso-modal');
    if (!modal) return false;
    hook(modal);
    return true;
  }

  requestAnimationFrame(() => {
    if (tryHook()) return;
  });

  const observer = new MutationObserver(() => {
    if (tryHook()) observer.disconnect();
  });

  observer.observe(document.documentElement, { childList: true, subtree: true });
})();
