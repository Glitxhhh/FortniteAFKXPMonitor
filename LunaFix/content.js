// Pretend to Luna that its fullscreen button worked, without real element fullscreen or keyboard lock.
(() => {
  let element = null;
  let savedStyle = null;

  const current = () => (element && element.isConnected ? element : null);

  function announce(target) {
    const where = target.isConnected ? target : document;
    for (const name of ['fullscreenchange', 'webkitfullscreenchange']) {
      where.dispatchEvent(new Event(name, { bubbles: true }));
    }
    window.dispatchEvent(new Event('resize'));
  }

  function restore() {
    const old = element;
    if (!old) return null;
    if (savedStyle === null) old.removeAttribute('style');
    else old.setAttribute('style', savedStyle);
    element = null;
    return old;
  }

  function enter() {
    restore();
    element = this;
    savedStyle = this.getAttribute('style');
    const fill = { position: 'fixed', inset: '0', width: '100vw', height: '100vh',
                   'max-width': 'none', 'max-height': 'none', margin: '0',
                   'z-index': '2147483647', background: '#000' };
    for (const [key, value] of Object.entries(fill)) this.style.setProperty(key, value, 'important');
    setTimeout(() => announce(this));
    return Promise.resolve();
  }

  function exit() {
    const old = restore();
    if (old) setTimeout(() => announce(old));
    return Promise.resolve();
  }

  for (const name of ['requestFullscreen', 'webkitRequestFullscreen', 'webkitRequestFullScreen']) {
    Element.prototype[name] = enter;
  }
  for (const name of ['exitFullscreen', 'webkitExitFullscreen', 'webkitCancelFullScreen']) {
    Document.prototype[name] = exit;
  }

  const getters = {
    fullscreenElement: current, webkitFullscreenElement: current, webkitCurrentFullScreenElement: current,
    fullscreen: () => current() !== null, webkitIsFullScreen: () => current() !== null,
  };
  for (const [name, get] of Object.entries(getters)) {
    Object.defineProperty(Document.prototype, name, { configurable: true, get });
  }

  if (window.Keyboard) {
    Keyboard.prototype.lock = () => Promise.resolve();
    Keyboard.prototype.unlock = () => {};
  }
})();
