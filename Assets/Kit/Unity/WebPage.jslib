mergeInto(LibraryManager.library, {
  KitReducedMotion: function () {
    return window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 1 : 0
  },
  // Unity's Input.touchSupported is true in a web build even on a computer with no touch screen.
  KitFingerFirst: function () {
    return window.matchMedia('(pointer: coarse)').matches ? 1 : 0
  },
  KitShareState: function (json) {
    window.gameState = UTF8ToString(json)
  },
  // A hidden tab stops the game loop but not the sound, so the music would play on.
  KitSleepWhenHidden: function () {
    document.addEventListener('visibilitychange', function () {
      var audio = typeof WEBAudio === 'undefined' ? null : WEBAudio.audioContext
      if (!audio) return
      if (document.hidden) audio.suspend()
      else audio.resume()
    })
  },
})
