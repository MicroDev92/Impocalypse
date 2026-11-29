// Copies text to the clipboard from a Web build (see UI/WebClipboard.cs).
//
// Browsers only allow clipboard writes during a user gesture, and Unity handles a
// tap a frame after the browser's own event - outside the gesture. So C# calls
// this on pointer DOWN, and the copy runs on the matching pointer UP / touch end /
// click, which is still part of the gesture.
mergeInto(LibraryManager.library, {
  ImpCopyOnRelease: function (ptr) {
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
    }

    ['pointerup', 'touchend', 'mouseup', 'click'].forEach(function (type) {
      document.addEventListener(type, copy, true);
    });
  }
});
