// Pictures from the device, and saved files that survive closing the page.
var FileBridge = {
  $files: {
    // Must match the states in ImagePicker.
    NONE: 0, WAITING: 1, READY: 2, FAILED: 3,
    state: 0,
    bytes: null
  },

  // Opens the file window of the browser. The picture becomes a JPEG no larger than most pixels
  // on its longer side, so photos of any size and format stay small.
  BFFile_PickImage: function (most) {
    var input = document.createElement('input');
    input.type = 'file';
    input.accept = 'image/*';
    input.style.display = 'none';
    document.body.appendChild(input);
    files.state = files.WAITING;
    files.bytes = null;
    var fail = function (error) {
      console.warn('Picture could not be read: ' + error);
      files.state = files.FAILED;
    };
    input.addEventListener('cancel', function () { files.state = files.NONE; input.remove(); });
    input.addEventListener('change', function () {
      var file = input.files[0];
      input.remove();
      if (!file) { files.state = files.NONE; return; }
      var address = URL.createObjectURL(file);
      var image = new Image();
      image.onerror = function () { URL.revokeObjectURL(address); fail('unknown format'); };
      image.onload = function () {
        URL.revokeObjectURL(address);
        var scale = Math.min(1, most / Math.max(image.naturalWidth, image.naturalHeight));
        var canvas = document.createElement('canvas');
        canvas.width = Math.max(1, Math.round(image.naturalWidth * scale));
        canvas.height = Math.max(1, Math.round(image.naturalHeight * scale));
        var context = canvas.getContext('2d');
        // JPEG knows no transparency.
        context.fillStyle = '#12362c';
        context.fillRect(0, 0, canvas.width, canvas.height);
        context.drawImage(image, 0, 0, canvas.width, canvas.height);
        canvas.toBlob(function (blob) {
          if (!blob) { fail('no JPEG'); return; }
          blob.arrayBuffer().then(function (buffer) {
            files.bytes = new Uint8Array(buffer);
            files.state = files.READY;
          }).catch(fail);
        }, 'image/jpeg', 0.86);
      };
      image.src = address;
    });
    input.click();
  },

  BFFile_GetState: function () { return files.state; },
  BFFile_GetSize: function () { return files.bytes ? files.bytes.length : 0; },

  BFFile_Take: function (buffer) {
    if (files.bytes) HEAPU8.set(files.bytes, buffer);
    files.bytes = null;
    files.state = files.NONE;
  },

  // Downloads a file made by the game. Names and bytes are copied, because the memory is used again.
  BFFile_Save: function (name, type, bytes, size) {
    var file = new Blob([HEAPU8.slice(bytes, bytes + size)], { type: UTF8ToString(type) });
    var address = URL.createObjectURL(file);
    var link = document.createElement('a');
    link.href = address;
    link.download = UTF8ToString(name);
    document.body.appendChild(link);
    link.click();
    link.remove();
    setTimeout(function () { URL.revokeObjectURL(address); }, 60000);
  },

  // Browsers only keep what was written to their database.
  BFFile_Keep: function () {
    FS.syncfs(false, function (error) { if (error) console.warn('Files could not be kept: ' + error); });
  }
};

autoAddDeps(FileBridge, '$files');
mergeInto(LibraryManager.library, FileBridge);
