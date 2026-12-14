// Synchronous GET used by TFUtils to read StreamingAssets text files in WebGL builds,
// where the game's loading code expects file reads to finish immediately.
// Returns the response text, or null when the request fails.
mergeInto(LibraryManager.library, {
  CWSyncGetText: function (urlPtr) {
    var url = UTF8ToString(urlPtr);
    try {
      var xhr = new XMLHttpRequest();
      xhr.open("GET", url, false);
      xhr.send(null);
      if (xhr.status >= 200 && xhr.status < 300) {
        var text = xhr.responseText;
        var size = lengthBytesUTF8(text) + 1;
        var buffer = _malloc(size);
        stringToUTF8(text, buffer, size);
        return buffer;
      }
    } catch (e) {
      console.error("CWSyncGetText failed for " + url, e);
    }
    return 0;
  }
});
