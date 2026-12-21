// Opens a URL in a new browser tab from a Unity Web build.
//
// Browsers only allow new tabs in direct response to a click or key press, but Unity handles
// input a frame later, outside that browser event. So the game calls this on key/mouse DOWN,
// and the tab is opened on the following key/mouse UP, which counts as a real user action.
mergeInto(LibraryManager.library, {
  OpenUrlOnNextInput: function (urlPtr) {
    var url = UTF8ToString(urlPtr);
    var events = ["mouseup", "keyup", "touchend"];
    var open = function () {
      events.forEach(function (e) { document.removeEventListener(e, open, true); });
      window.open(url, "_blank", "noopener");
    };
    events.forEach(function (e) { document.addEventListener(e, open, true); });
  }
});
