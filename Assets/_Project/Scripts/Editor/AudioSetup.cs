using System;
using System.IO;
using System.Linq;
using System.Reflection;
using HoldShift.Audio;
using HoldShift.Gameplay;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HoldShift.Editor
{
    public static class AudioSetup
    {
        private const string PlaylistPath = "Assets/_Project/Data/AmbientPlaylist_Main.asset";
        private const string MusicFolder = "Assets/_Project/Audio/Music/PurpleCat - Night Train";
        private const string HumPath = "Assets/_Project/Audio/SFX/HoldShift_Hum.wav";
        private const string PressPath = "Assets/_Project/Audio/SFX/KeyPress.wav";
        private const string ReleasePath = "Assets/_Project/Audio/SFX/KeyRelease.wav";

        public static void Create(HoldShiftGame game)
        {
            string[] trackPaths = AssetDatabase.FindAssets("t:AudioClip", new[] { MusicFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => Path.GetFileNameWithoutExtension(path) == "Night Train" ? 0 : 1)
                .ThenBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            if (trackPaths.Length == 0)
            {
                throw new InvalidOperationException($"No music tracks found in {MusicFolder}");
            }

            AudioClip[] tracks = trackPaths.Select(path => ImportClip(path, true)).ToArray();
            AudioClip hum = ImportClip(HumPath, false);
            AudioClip press = ImportClip(PressPath, false);
            AudioClip release = ImportClip(ReleasePath, false);
            AmbientPlaylistDefinition playlist = GetOrCreatePlaylist(tracks);

            GameObject root = new("Audio");
            GameObject backgroundObject = new("Background", typeof(AudioSource));
            backgroundObject.transform.SetParent(root.transform, false);
            AudioSource backgroundSource = backgroundObject.GetComponent<AudioSource>();
            ConfigureSource(backgroundSource, false);
            AmbientPlaylistPlayer background = backgroundObject.AddComponent<AmbientPlaylistPlayer>();
            SetField(background, "playlist", playlist);

            GameObject humObject = new("Charge Hum", typeof(AudioSource));
            humObject.transform.SetParent(root.transform, false);
            AudioSource humSource = humObject.GetComponent<AudioSource>();
            humSource.clip = hum;
            ConfigureSource(humSource, true);

            GameObject sfxObject = new("Key SFX", typeof(AudioSource));
            sfxObject.transform.SetParent(root.transform, false);
            AudioSource sfxSource = sfxObject.GetComponent<AudioSource>();
            ConfigureSource(sfxSource, false);

            ShiftAudioPresenter presenter = root.AddComponent<ShiftAudioPresenter>();
            SetField(presenter, "game", game);
            SetField(presenter, "background", background);
            SetField(presenter, "humSource", humSource);
            SetField(presenter, "sfxSource", sfxSource);
            SetField(presenter, "pressClip", press);
            SetField(presenter, "releaseClip", release);
        }

        private static AudioClip ImportClip(string path, bool music)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer != null)
            {
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
                settings.quality = music ? 0.65f : 0.55f;
                settings.preloadAudioData = true;
                importer.defaultSampleSettings = settings;
                importer.loadInBackground = music;
                importer.forceToMono = !music;

                if (music)
                {
                    AudioImporterSampleSettings webglSettings = importer.GetOverrideSampleSettings("WebGL");
                    webglSettings.loadType = AudioClipLoadType.CompressedInMemory;
                    webglSettings.compressionFormat = AudioCompressionFormat.AAC;
                    webglSettings.quality = 0.55f;
                    webglSettings.preloadAudioData = true;
                    importer.SetOverrideSampleSettings("WebGL", webglSettings);
                }

                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        private static AmbientPlaylistDefinition GetOrCreatePlaylist(AudioClip[] tracks)
        {
            AmbientPlaylistDefinition playlist = AssetDatabase.LoadAssetAtPath<AmbientPlaylistDefinition>(PlaylistPath);
            bool isNew = playlist == null;
            if (isNew)
            {
                playlist = ScriptableObject.CreateInstance<AmbientPlaylistDefinition>();
            }

            SetField(playlist, "tracks", tracks);
            SetField(playlist, "switchFadeDuration", 0.25f);
            if (isNew)
            {
                AssetDatabase.CreateAsset(playlist, PlaylistPath);
            }

            AssetDatabase.SaveAssets();
            return playlist;
        }

        private static void ConfigureSource(AudioSource source, bool loop)
        {
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.volume = loop ? 0f : 1f;
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
            {
                throw new MissingFieldException(target.GetType().Name, name);
            }
            field.SetValue(target, value);
            if (target is Object unityObject)
            {
                EditorUtility.SetDirty(unityObject);
            }
        }
    }
}
