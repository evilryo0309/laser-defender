mergeInto(LibraryManager.library, {
  KitReducedMotion: function () {
    return window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 1 : 0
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
