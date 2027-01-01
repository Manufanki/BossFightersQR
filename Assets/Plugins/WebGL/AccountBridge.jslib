// Signing in leaves the page. What has to survive is kept by the tab.
mergeInto(LibraryManager.library, {
  BFAccount_Leave: function (address, secret, note) {
    sessionStorage.setItem('bf-sign-in-secret', UTF8ToString(secret));
    sessionStorage.setItem('bf-sign-in-note', UTF8ToString(note));
    window.location.assign(UTF8ToString(address));
  },

  BFAccount_TakeSecret__deps: ['$bfAccountTake'],
  BFAccount_TakeSecret: function () {
    // Somebody who came back with the back button has not answered.
    var address = new URL(window.location.href);
    var hasAnswer = address.searchParams.has('code') || address.searchParams.has('error') || address.hash.indexOf('error') >= 0;
    var secret = bfAccountTake('bf-sign-in-secret', hasAnswer);
    return secret;
  },

  BFAccount_TakeNote__deps: ['$bfAccountTake'],
  BFAccount_TakeNote: function () { return bfAccountTake('bf-sign-in-note', true); },

  $bfAccountTake: function (name, isWanted) {
    var text = (isWanted && sessionStorage.getItem(name)) || '';
    sessionStorage.removeItem(name);
    var size = lengthBytesUTF8(text) + 1;
    var buffer = _malloc(size);
    stringToUTF8(text, buffer, size);
    return buffer;
  },

  // The code only works once, so it must not stay for reloading or sharing.
  BFAccount_CleanAddress: function () {
    var address = new URL(window.location.href);
    ['code', 'error', 'error_code', 'error_description', 'sb'].forEach(function (name) { address.searchParams.delete(name); });
    address.hash = '';
    window.history.replaceState(null, '', address);
  }
});
