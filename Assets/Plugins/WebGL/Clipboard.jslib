// Copies text to the clipboard from a Web build (see UI/WebClipboard.cs).
//
// Browsers only allow clipboard writes during a user gesture, and Unity handles a
// tap a frame after the browser's own event - outside the gesture. So C# calls
// this on pointer DOWN, and the copy runs on the matching pointer UP / touch end /
// click, which is still part of the gesture.
mergeInto(LibraryManager.library, {
  // A touch device with the Web Share API: phones and tablets. Desktop browsers
  // that have it too (Chrome on Windows) would pop a share dialog nobody wants
  // there, so the coarse-pointer check keeps them on plain copy.
  $_impCanShare: function () {
    try {
      return !!(navigator.share && window.matchMedia && window.matchMedia('(pointer: coarse)').matches);
    } catch (e) { return false; }
  },

  ImpCanShare: function () { return _impCanShare() ? 1 : 0; },
  ImpCanShare__deps: ['$_impCanShare'],

  ImpCopyOnRelease__deps: ['$_impCanShare'],
  ImpCopyOnRelease: function (ptr, shareFlag) {
    var text = UTF8ToString(ptr);

    function fallback() {
      try {
        var ta = document.createElement('textarea');
        ta.value = text;
        ta.setAttribute('readonly', '');
        ta.style.position = 'fixed';
        ta.style.top = '0';
        ta.style.opacity = '0';
        document.body.appendChild(ta);
        ta.select();
        ta.setSelectionRange(0, text.length);
        var ok = document.execCommand('copy');
        document.body.removeChild(ta);
        return ok;
      } catch (e) { return false; }
    }

    var share = !!shareFlag && _impCanShare();
    var done = false;
    function copy() {
      if (done) return;
      done = true;
      ['pointerup', 'touchend', 'mouseup', 'click'].forEach(function (type) {
        document.removeEventListener(type, copy, true);
      });
      // The old textarea copy first: it runs synchronously, so it is still inside
      // the gesture, and it works in iframes (itch.io) where the async Clipboard
      // API may be blocked by permissions. The modern API is the second try.
      if (!fallback() && navigator.clipboard && navigator.clipboard.writeText) {
        navigator.clipboard.writeText(text).catch(function () { });
      }
      // On a phone, also open the system share sheet (WhatsApp, Viber, ...): one
      // tap to send the invite instead of copy, switch app, paste. Still inside
      // the gesture, which navigator.share requires. Cancelling it is fine - the
      // link is already on the clipboard.
      if (share) {
        try {
          navigator.share({ title: 'Impocalypse', text: 'Join my game of Impocalypse!', url: text })
            .catch(function () { });
        } catch (e) { }
      }
    }

    ['pointerup', 'touchend', 'mouseup', 'click'].forEach(function (type) {
      document.addEventListener(type, copy, true);
    });
  }
});
