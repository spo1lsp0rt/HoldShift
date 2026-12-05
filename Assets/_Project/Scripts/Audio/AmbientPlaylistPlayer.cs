using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace HoldShift.Audio
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class AmbientPlaylistPlayer : MonoBehaviour
    {
        [SerializeField] private AmbientPlaylistDefinition playlist;

        private AudioSource source;
        private AudioClip[] tracks = Array.Empty<AudioClip>();
        private Coroutine transition;
        private Coroutine trackEnd;
        private int targetIndex;
        private float volumeEnvelope;
        private bool started;

        public static AmbientPlaylistPlayer Instance { get; private set; }
        public static event Action<AmbientPlaylistPlayer> InstanceChanged;

        private const string VolumeKey = "HoldShift.MusicVolume";
        private float lastAudibleVolume = 1f;

        public event Action<string> CurrentTrackChanged;
        public event Action<float> VolumeChanged;

        public float Volume { get; private set; } = 1f;
        public int TrackCount => tracks.Length;
        public int CurrentIndex { get; private set; } = -1;
        public string CurrentTrackName
        {
            get
            {
                int index = CurrentIndex >= 0 ? CurrentIndex : tracks.Length > 0 ? 0 : -1;
                return index >= 0 ? FormatTrackName(tracks[index].name) : string.Empty;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            source = GetComponent<AudioSource>();
            tracks = playlist != null
                ? playlist.Tracks.Where(clip => clip != null).ToArray()
                : Array.Empty<AudioClip>();

            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.priority = 64;
            source.ignoreListenerPause = true;
            Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
            lastAudibleVolume = Volume > 0f ? Volume : 1f;
            ApplyVolume();
            InstanceChanged?.Invoke(this);
        }

        private void OnDestroy()
        {
            if (Instance != this)
            {
                return;
            }

            Instance = null;
            InstanceChanged?.Invoke(null);
        }

        public void StartPlayback()
        {
            if (started || tracks.Length == 0)
            {
                return;
            }

            started = true;
            PlayTrack(0, false);
            volumeEnvelope = 0f;
            ApplyVolume();
            transition = StartCoroutine(FadeIn(playlist != null ? playlist.FadeInSeconds : 0f));
        }

        public void Next()
        {
            RequestRelativeSwitch(1);
        }

        public void Previous()
        {
            RequestRelativeSwitch(-1);
        }

        public void SetVolume(float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (Mathf.Approximately(Volume, clamped))
            {
                return;
            }

            Volume = clamped;
            if (Volume > 0f)
            {
                lastAudibleVolume = Volume;
            }

            PlayerPrefs.SetFloat(VolumeKey, Volume);
            ApplyVolume();
            VolumeChanged?.Invoke(Volume);
        }

        public void ToggleMute()
        {
            SetVolume(Volume > 0f ? 0f : lastAudibleVolume);
        }

        public static int WrapIndex(int index, int count)
        {
            if (count <= 0)
            {
                return -1;
            }

            return (index % count + count) % count;
        }

        public static string FormatTrackName(string assetName)
        {
            return string.IsNullOrWhiteSpace(assetName)
                ? string.Empty
                : assetName.Trim().Replace('_', ' ').ToUpperInvariant();
        }

        private void RequestRelativeSwitch(int direction)
        {
            if (tracks.Length <= 1)
            {
                return;
            }

            int basis = started && CurrentIndex >= 0 ? targetIndex : 0;
            targetIndex = WrapIndex(basis + direction, tracks.Length);

            if (!started)
            {
                started = true;
                PlayTrack(targetIndex, false);
                volumeEnvelope = 0f;
                ApplyVolume();
                transition = StartCoroutine(FadeIn(playlist != null ? playlist.FadeInSeconds : 0f));
                return;
            }

            if (transition != null)
            {
                StopCoroutine(transition);
            }

            transition = StartCoroutine(SwitchTrack(targetIndex));
        }

        private IEnumerator SwitchTrack(int index)
        {
            StopTrackEndTimer();

            float duration = playlist != null ? playlist.SwitchFadeDuration : 0f;
            float startEnvelope = volumeEnvelope;
            float fadeOutDuration = duration * 0.5f;
            float elapsed = 0f;

            while (elapsed < fadeOutDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                volumeEnvelope = Mathf.Lerp(startEnvelope, 0f, Mathf.Clamp01(elapsed / fadeOutDuration));
                ApplyVolume();
                yield return null;
            }

            PlayTrack(index, duration > 0f);
            if (duration > 0f)
            {
                yield return FadeIn(duration * 0.5f);
            }

            transition = null;
        }

        private void PlayTrack(int index, bool fadeIn)
        {
            if (tracks.Length == 0)
            {
                return;
            }

            CurrentIndex = WrapIndex(index, tracks.Length);
            targetIndex = CurrentIndex;
            AudioClip clip = tracks[CurrentIndex];
            source.Stop();
            source.clip = clip;
            volumeEnvelope = fadeIn ? 0f : 1f;
            ApplyVolume();
            source.Play();
            CurrentTrackChanged?.Invoke(CurrentTrackName);
            trackEnd = StartCoroutine(AdvanceAfter(clip));
        }

        private IEnumerator FadeIn(float duration)
        {
            float startEnvelope = volumeEnvelope;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                volumeEnvelope = Mathf.Lerp(startEnvelope, 1f, Mathf.Clamp01(elapsed / duration));
                ApplyVolume();
                yield return null;
            }

            volumeEnvelope = 1f;
            ApplyVolume();
        }

        private IEnumerator AdvanceAfter(AudioClip expectedClip)
        {
            while (expectedClip.loadState == AudioDataLoadState.Unloaded ||
                   expectedClip.loadState == AudioDataLoadState.Loading)
            {
                yield return null;
            }

            yield return new WaitForSecondsRealtime(Mathf.Max(0.05f, expectedClip.length));
            if (!started || source.clip != expectedClip)
            {
                yield break;
            }

            trackEnd = null;
            PlayTrack(CurrentIndex + 1, false);
        }

        private void StopTrackEndTimer()
        {
            if (trackEnd == null)
            {
                return;
            }

            StopCoroutine(trackEnd);
            trackEnd = null;
        }

        private void ApplyVolume()
        {
            if (source != null)
            {
                source.volume = (playlist != null ? playlist.Volume : 1f) * Volume * volumeEnvelope;
            }
        }
    }
}
