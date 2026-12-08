using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace HoldShift.Core
{
    [Serializable]
    public sealed class PersistentSaveData
    {
        public int version = PersistentSave.Version;
        public string playerName = string.Empty;
        public string playerId = string.Empty;
        public string editToken = string.Empty;
        public string bestScore = "0";
        public string syncedScore = "0";
        public float musicVolume = 1f;
    }

    public static class PersistentSave
    {
        public const int Version = 2;
        private const string StorageKey = "TheSomethingGood.HoldShift.Save.v2";

        private static PersistentSaveData data;

        public static PersistentSaveData Data => data ??= Load();

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern IntPtr HoldShiftLoadFixedSave();

        [DllImport("__Internal")]
        private static extern void HoldShiftFreeFixedSave(IntPtr pointer);

        [DllImport("__Internal")]
        private static extern int HoldShiftWriteFixedSave(string json);
#endif

        public static void Save()
        {
            string json = JsonUtility.ToJson(Data);
            bool saved;

#if UNITY_WEBGL && !UNITY_EDITOR
            saved = HoldShiftWriteFixedSave(json) == 1;
#else
            try
            {
                PlayerPrefs.SetString(StorageKey, json);
                PlayerPrefs.Save();
                saved = true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Could not save game data: {exception.Message}");
                saved = false;
            }
#endif

            if (!saved)
            {
                Debug.LogWarning("Could not save game data in browser storage.");
            }
        }

        private static PersistentSaveData Load()
        {
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                IntPtr pointer = HoldShiftLoadFixedSave();
                if (pointer == IntPtr.Zero)
                {
                    return new PersistentSaveData();
                }

                string json;
                try
                {
                    json = Marshal.PtrToStringUTF8(pointer);
                }
                finally
                {
                    HoldShiftFreeFixedSave(pointer);
                }
#else
                string json = PlayerPrefs.GetString(StorageKey, string.Empty);
#endif

                if (string.IsNullOrWhiteSpace(json))
                {
                    return new PersistentSaveData();
                }

                PersistentSaveData loaded = JsonUtility.FromJson<PersistentSaveData>(json);
                if (loaded == null || loaded.version != Version)
                {
                    return new PersistentSaveData();
                }

                loaded.playerName ??= string.Empty;
                loaded.playerId ??= string.Empty;
                loaded.editToken ??= string.Empty;
                loaded.bestScore = string.IsNullOrWhiteSpace(loaded.bestScore) ? "0" : loaded.bestScore;
                loaded.syncedScore = string.IsNullOrWhiteSpace(loaded.syncedScore) ? "0" : loaded.syncedScore;
                loaded.musicVolume = float.IsFinite(loaded.musicVolume) ? Mathf.Clamp01(loaded.musicVolume) : 1f;
                return loaded;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Could not load game data: {exception.Message}");
                return new PersistentSaveData();
            }
        }
    }
}
