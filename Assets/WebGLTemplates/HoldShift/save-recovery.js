function holdShiftRecoverSave() {
  var storageKey = "TheSomethingGood.HoldShift.Save.v2";

  try {
    if (window.localStorage.getItem(storageKey)) {
      return Promise.resolve(false);
    }
  } catch (error) {
    console.warn("HOLD SHIFT: local save is unavailable", error);
    return Promise.resolve(false);
  }

  if (!window.indexedDB) {
    return Promise.resolve(false);
  }

  function readLegacyValues(contents) {
    var bytes;
    if (contents instanceof Uint8Array) {
      bytes = contents;
    } else if (contents instanceof ArrayBuffer) {
      bytes = new Uint8Array(contents);
    } else if (ArrayBuffer.isView(contents)) {
      bytes = new Uint8Array(contents.buffer, contents.byteOffset, contents.byteLength);
    } else {
      return null;
    }

    if (bytes.length < 16) {
      return null;
    }

    var signature = [85, 110, 105, 116, 121, 80, 114, 102];
    for (var i = 0; i < signature.length; i++) {
      if (bytes[i] !== signature[i]) {
        return null;
      }
    }

    var offset = 16;
    var view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
    var decoder = new TextDecoder("utf-8");
    var values = Object.create(null);

    function requireBytes(count) {
      if (count < 0 || offset + count > bytes.length) {
        throw new Error("Invalid PlayerPrefs data");
      }
    }

    function readByte() {
      requireBytes(1);
      return bytes[offset++];
    }

    function readUInt32() {
      requireBytes(4);
      var value = view.getUint32(offset, true);
      offset += 4;
      return value;
    }

    function readText(length) {
      requireBytes(length);
      var value = decoder.decode(bytes.subarray(offset, offset + length));
      offset += length;
      return value;
    }

    try {
      while (offset < bytes.length) {
        var key = readText(readByte());
        var marker = readByte();

        if (marker === 0xfd) {
          requireBytes(4);
          values[key] = view.getFloat32(offset, true);
          offset += 4;
        } else if (marker === 0xfe) {
          requireBytes(4);
          values[key] = view.getInt32(offset, true);
          offset += 4;
        } else if (marker === 0x80) {
          values[key] = readText(readUInt32());
        } else if (marker <= 0x7f) {
          values[key] = readText(marker);
        } else {
          return null;
        }
      }
    } catch (error) {
      return null;
    }

    return values;
  }

  function readScore(values, key) {
    var text = typeof values[key] === "string" ? values[key] : "0";
    var value = Number(text);
    return Number.isFinite(value) && value >= 0
      ? { text: text, value: value }
      : { text: "0", value: 0 };
  }

  function createCandidate(record) {
    var values = readLegacyValues(record.value && record.value.contents);
    if (!values) {
      return null;
    }

    var playerName = values["HoldShift.PlayerName"];
    var playerId = values["HoldShift.PlayerId"];
    var editToken = values["HoldShift.EditToken"];

    if (typeof playerName !== "string" ||
        !/^[A-Z0-9 _-]{2,12}$/.test(playerName) ||
        playerName.trim() !== playerName ||
        typeof playerId !== "string" ||
        !/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(playerId) ||
        typeof editToken !== "string" ||
        !/^[0-9a-f]{32}$/i.test(editToken)) {
      return null;
    }

    var bestScore = readScore(values, "HoldShift.BestScore");
    var syncedScore = readScore(values, "HoldShift.SyncedScore");
    var musicVolume = values["HoldShift.MusicVolume"];
    if (typeof musicVolume !== "number" || !Number.isFinite(musicVolume) ||
        musicVolume < 0 || musicVolume > 1) {
      musicVolume = 1;
    }

    var timestamp = new Date(record.value.timestamp).getTime();
    return {
      timestamp: Number.isFinite(timestamp) ? timestamp : 0,
      bestScoreValue: bestScore.value,
      syncedScoreValue: syncedScore.value,
      save: {
        version: 2,
        playerName: playerName,
        playerId: playerId,
        editToken: editToken,
        bestScore: bestScore.text,
        syncedScore: syncedScore.text,
        musicVolume: musicVolume
      }
    };
  }

  function isBetter(candidate, current) {
    if (!current) {
      return true;
    }
    if (candidate.bestScoreValue !== current.bestScoreValue) {
      return candidate.bestScoreValue > current.bestScoreValue;
    }
    if (candidate.syncedScoreValue !== current.syncedScoreValue) {
      return candidate.syncedScoreValue > current.syncedScoreValue;
    }
    return candidate.timestamp < current.timestamp;
  }

  return new Promise(function (resolve) {
    var request;
    try {
      request = window.indexedDB.open("/idbfs");
    } catch (error) {
      resolve(false);
      return;
    }

    request.onerror = function () {
      resolve(false);
    };

    request.onsuccess = function () {
      var db = request.result;
      var settled = false;

      function finish(recovered, best) {
        if (settled) {
          return;
        }
        settled = true;

        if (recovered && best) {
          try {
            window.localStorage.setItem(storageKey, JSON.stringify(best.save));
            console.info("HOLD SHIFT: recovered save for " + best.save.playerName);
          } catch (error) {
            console.warn("HOLD SHIFT: could not store recovered save", error);
            recovered = false;
          }
        }

        db.close();
        resolve(recovered);
      }

      if (!db.objectStoreNames.contains("FILE_DATA")) {
        finish(false);
        return;
      }

      var best = null;
      var transaction;
      try {
        transaction = db.transaction("FILE_DATA", "readonly");
      } catch (error) {
        finish(false);
        return;
      }

      transaction.oncomplete = function () {
        finish(best !== null, best);
      };
      transaction.onabort = function () {
        finish(false);
      };
      transaction.onerror = function () {
        finish(false);
      };

      var cursorRequest = transaction.objectStore("FILE_DATA").openCursor();
      cursorRequest.onsuccess = function (event) {
        var cursor = event.target.result;
        if (!cursor) {
          return;
        }

        if (String(cursor.key).endsWith("/PlayerPrefs")) {
          try {
            var candidate = createCandidate({
              value: cursor.value
            });
            if (candidate && isBetter(candidate, best)) {
              best = candidate;
            }
          } catch (error) {
          }
        }

        cursor.continue();
      };
      cursorRequest.onerror = function () {
        finish(false);
      };
    };
  });
}
