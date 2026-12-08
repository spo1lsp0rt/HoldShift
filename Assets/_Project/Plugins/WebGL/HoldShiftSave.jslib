mergeInto(LibraryManager.library, {
  HoldShiftLoadFixedSave: function () {
    try {
      var json = window.localStorage.getItem("TheSomethingGood.HoldShift.Save.v2");
      if (!json) {
        return 0;
      }

      var bufferSize = lengthBytesUTF8(json) + 1;
      var buffer = _malloc(bufferSize);
      stringToUTF8(json, buffer, bufferSize);
      return buffer;
    } catch (error) {
      console.warn("HOLD SHIFT: local save is unavailable", error);
      return 0;
    }
  },

  HoldShiftFreeFixedSave: function (pointer) {
    _free(pointer);
  },

  HoldShiftWriteFixedSave: function (jsonPointer) {
    try {
      window.localStorage.setItem(
        "TheSomethingGood.HoldShift.Save.v2",
        UTF8ToString(jsonPointer)
      );
      return 1;
    } catch (error) {
      console.warn("HOLD SHIFT: could not write local save", error);
      return 0;
    }
  }
});
