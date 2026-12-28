mergeInto(LibraryManager.library, {
  BossFightersSyncFileSystem: function () {
    if (typeof FS !== 'undefined' && FS.syncfs) {
      if (Module.bossFightersSyncing) {
        Module.bossFightersSyncPending = true;
        return;
      }
      var runSync = function () {
        Module.bossFightersSyncing = true;
        FS.syncfs(false, function (error) {
          Module.bossFightersSyncing = false;
          if (error) console.error('Boss Fighters persistent storage sync failed', error);
          if (Module.bossFightersSyncPending) {
            Module.bossFightersSyncPending = false;
            runSync();
          }
        });
      };
      runSync();
    }
  },

  BossFightersPickImage: function (gameObjectNamePointer, callbackMethodPointer) {
    var gameObjectName = UTF8ToString(gameObjectNamePointer);
    var callbackMethod = UTF8ToString(callbackMethodPointer);
    var input = document.createElement('input');
    input.type = 'file';
    input.accept = 'image/png,image/jpeg';
    input.style.display = 'none';
    document.body.appendChild(input);

    var completed = false;
    var finish = function (payload) {
      if (completed) return;
      completed = true;
      SendMessage(gameObjectName, callbackMethod, JSON.stringify(payload));
      input.remove();
    };

    input.addEventListener('change', function () {
      var file = input.files && input.files[0];
      if (!file) {
        finish({ cancelled: true });
        return;
      }
      var sendBlob = function (blob, contentType) {
        var reader = new FileReader();
        reader.onload = function () {
          var bytes = new Uint8Array(reader.result);
          var binary = '';
          var chunkSize = 0x8000;
          for (var offset = 0; offset < bytes.length; offset += chunkSize) {
            binary += String.fromCharCode.apply(null, bytes.subarray(offset, offset + chunkSize));
          }
          finish({
            cancelled: false,
            fileName: file.name,
            contentType: contentType,
            base64: btoa(binary)
          });
        };
        reader.onerror = function () { finish({ cancelled: true }); };
        reader.readAsArrayBuffer(blob);
      };

      if (typeof createImageBitmap === 'function') {
        createImageBitmap(file, { imageOrientation: 'from-image' }).then(function (bitmap) {
          var canvas = document.createElement('canvas');
          canvas.width = bitmap.width;
          canvas.height = bitmap.height;
          canvas.getContext('2d').drawImage(bitmap, 0, 0);
          bitmap.close();
          canvas.toBlob(function (blob) {
            if (blob) sendBlob(blob, 'image/png');
            else sendBlob(file, file.type);
          }, 'image/png');
        }).catch(function () { sendBlob(file, file.type); });
      } else {
        sendBlob(file, file.type);
      }
    });
    window.addEventListener('focus', function handlePickerFocus() {
      window.removeEventListener('focus', handlePickerFocus);
      setTimeout(function () {
        if (!completed && (!input.files || input.files.length === 0))
          finish({ cancelled: true });
      }, 300);
    });
    input.click();
  }
});