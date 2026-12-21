// Read the browser's standard layout directly so WebKit, Xbox Wireless and
// Chromium USB devices use the same seat order as the native Input System.
mergeInto(LibraryManager.library, {
  TQ_Status: function (screen, phase, people, description) {
    var canvas = Module["canvas"];
    canvas.dataset.screen = UTF8ToString(screen);
    canvas.dataset.phase = UTF8ToString(phase);
    canvas.dataset.players = people;
    canvas.setAttribute("aria-label", UTF8ToString(description));
  },
  TQ_ReadPads: function (buffer) {
    var pads = navigator.getGamepads ? navigator.getGamepads() : [];
    for (var i = 0; i < 8; ++i) {
      var p = pads[i];
      var start = (buffer >> 2) + i * 20;
      HEAPF32[start] = (p && p.connected) ? 1 : 0;
      if (p && p.connected) {
        HEAPF32[start + 1] = p.axes[0] || 0;
        HEAPF32[start + 2] = -(p.axes[1] || 0);
        for (var bit=0;bit<17;++bit) {
          HEAPF32[start+3+bit]=p.buttons[bit] ? p.buttons[bit].value : 0;
        }
      }
    }
  },
  TQ_Touch: function () {
    return (navigator.maxTouchPoints>0 && window.matchMedia('(pointer:coarse)').matches) ? 1 : 0;
  }
});
