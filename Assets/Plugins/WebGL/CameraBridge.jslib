// Camera access for the web player. Unity's WebCamTexture probes every camera while asking for
// permission and keeps the first stream open, which can block the other cameras on phones. This
// bridge opens exactly one stream and asks the browser for the front camera itself, so it does
// not depend on (localized) camera names.
var CameraBridge = {
  $bridge: {
    // Must match CameraState in C#.
    OFF: 0, STARTING: 1, RUNNING: 2, DENIED: 3, NO_CAMERA: 4, FAILED: 5,
    state: 0,
    request: 0,
    stream: null,
    video: null,
    context: null,
    deviceIds: [],
    currentId: '',
    facing: '',
    STORAGE_KEY: 'BossFighters.camera',

    // Storage can be blocked, e.g. in private windows. The game then starts with the default.
    loadChoice: function () {
      try { return JSON.parse(localStorage.getItem(bridge.STORAGE_KEY)) || {}; }
      catch (error) { return {}; }
    },

    saveChoice: function () {
      try { localStorage.setItem(bridge.STORAGE_KEY, JSON.stringify({ id: bridge.currentId, facing: bridge.facing })); }
      catch (error) { console.warn('Camera choice could not be stored: ' + error); }
    },

    release: function () {
      if (bridge.stream) {
        bridge.stream.getTracks().forEach(function (track) { track.onended = null; track.stop(); });
      }
      if (bridge.video) {
        bridge.video.srcObject = null;
        bridge.video.remove();
      }
      bridge.stream = null;
      bridge.video = null;
    },

    open: function (camera, width, height, remember) {
      var request = ++bridge.request;
      bridge.release();
      if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
        console.warn('Camera needs HTTPS (or localhost) and a current browser.');
        bridge.state = bridge.FAILED;
        return;
      }

      bridge.state = bridge.STARTING;
      camera.width = { ideal: width };
      camera.height = { ideal: height };
      navigator.mediaDevices.getUserMedia({ audio: false, video: camera }).then(function (stream) {
        if (request !== bridge.request) {
          stream.getTracks().forEach(function (track) { track.stop(); });
          return;
        }

        var track = stream.getVideoTracks()[0];
        bridge.stream = stream;
        var settings = track.getSettings ? track.getSettings() : {};
        bridge.currentId = settings.deviceId || '';
        bridge.facing = settings.facingMode || '';
        if (remember) bridge.saveChoice();
        // The system may take the camera away, e.g. when a phone locks its screen.
        track.onended = function () {
          bridge.release();
          bridge.state = bridge.FAILED;
        };

        // Safari only plays inline, muted videos that are part of the page.
        var video = document.createElement('video');
        video.setAttribute('playsinline', '');
        video.muted = true;
        video.autoplay = true;
        video.style.cssText = 'position:fixed;left:0;top:0;width:1px;height:1px;opacity:0;pointer-events:none';
        document.body.appendChild(video);
        video.srcObject = stream;
        bridge.video = video;

        return video.play().then(function () {
          return navigator.mediaDevices.enumerateDevices();
        }).then(function (devices) {
          if (request !== bridge.request) return;
          bridge.deviceIds = devices
            .filter(function (device) { return device.kind === 'videoinput' && device.deviceId; })
            .map(function (device) { return device.deviceId; });
          bridge.state = bridge.RUNNING;
        });
      }).catch(function (error) {
        if (request !== bridge.request) return;
        console.warn('Camera could not be started: ' + error);
        bridge.release();
        if (error.name === 'NotAllowedError' || error.name === 'SecurityError') bridge.state = bridge.DENIED;
        else if (error.name === 'NotFoundError' || error.name === 'OverconstrainedError') bridge.state = bridge.NO_CAMERA;
        else bridge.state = bridge.FAILED;
      });
    }
  },

  // Opens the camera chosen last time, otherwise the front camera. Both are only wishes: the
  // stored id may be outdated (Safari renews ids), and a desktop webcam faces nowhere.
  BFCamera_OpenDefault: function (width, height) {
    var choice = bridge.loadChoice();
    var camera = {};
    if (choice.id) camera.deviceId = { ideal: choice.id };
    if (choice.facing || !choice.id) camera.facingMode = { ideal: choice.facing || 'user' };
    bridge.open(camera, width, height, false);
  },

  BFCamera_OpenIndex: function (index, width, height) {
    if (index >= 0 && index < bridge.deviceIds.length)
      bridge.open({ deviceId: { exact: bridge.deviceIds[index] } }, width, height, true);
  },

  BFCamera_GetState: function () { return bridge.state; },
  BFCamera_GetCount: function () { return bridge.deviceIds.length; },
  BFCamera_IsRearCamera: function () { return bridge.facing === 'environment' ? 1 : 0; },
  BFCamera_GetCurrentIndex: function () { return bridge.deviceIds.indexOf(bridge.currentId); },

  BFCamera_Close: function () {
    bridge.request++;
    bridge.release();
    bridge.state = bridge.OFF;
  },

  // Copies the centre square of the current video frame as RGBA rows from top to bottom.
  // section is the share of the square to copy. Returns 0 if there is no picture yet.
  BFCamera_Grab: function (buffer, size, section) {
    var video = bridge.video;
    if (bridge.state !== bridge.RUNNING || !video || !video.videoWidth) return 0;

    if (!bridge.context) bridge.context = document.createElement('canvas').getContext('2d', { willReadFrequently: true });
    var canvas = bridge.context.canvas;
    if (canvas.width !== size) canvas.width = canvas.height = size;

    var side = Math.min(video.videoWidth, video.videoHeight) * section;
    bridge.context.drawImage(video, (video.videoWidth - side) / 2, (video.videoHeight - side) / 2, side, side, 0, 0, size, size);
    HEAPU8.set(bridge.context.getImageData(0, 0, size, size).data, buffer);
    return 1;
  }
};

autoAddDeps(CameraBridge, '$bridge');
mergeInto(LibraryManager.library, CameraBridge);
