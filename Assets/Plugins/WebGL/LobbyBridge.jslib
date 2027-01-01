// Link to a lobby: sharing it, and keeping it in the address of the page.
mergeInto(LibraryManager.library, {
  // Returns 1 if the device opens its own window for sharing, 0 if the link is copied.
  BFLobby_Share: function (textPointer, linkPointer) {
    var text = UTF8ToString(textPointer);
    var link = UTF8ToString(linkPointer);
    var copy = function () {
      if (navigator.clipboard && navigator.clipboard.writeText) {
        navigator.clipboard.writeText(link).catch(function () { window.prompt('Link zur Lobby:', link); });
      } else {
        window.prompt('Link zur Lobby:', link);
      }
    };

    var hasTouch = window.matchMedia && window.matchMedia('(pointer: coarse)').matches;
    if (navigator.share && hasTouch) {
      navigator.share({ title: 'Boss Fighters', text: text, url: link }).catch(function (error) {
        // Closing the window is no error.
        if (error.name !== 'AbortError') copy();
      });
      return 1;
    }
    copy();
    return 0;
  },

  BFLobby_ShowInAddress: function (codePointer) {
    var code = UTF8ToString(codePointer);
    var address = new URL(window.location.href);
    if (code) address.searchParams.set('lobby', code);
    else address.searchParams.delete('lobby');
    window.history.replaceState(null, '', address);
  }
});
