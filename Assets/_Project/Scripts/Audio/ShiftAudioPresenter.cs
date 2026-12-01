using HoldShift.Gameplay;
using UnityEngine;

namespace HoldShift.Audio
{
    [DisallowMultipleComponent]
    public sealed class ShiftAudioPresenter : MonoBehaviour
    {
        [SerializeField] private HoldShiftGame game;
        [SerializeField] private AmbientPlaylistPlayer background;
        [SerializeField] private AudioSource humSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip pressClip;
        [SerializeField] private AudioClip releaseClip;
        [SerializeField, Range(0f, 1f)] private float humMaxVolume = 0.12f;
        [SerializeField, Range(0f, 1f)] private float pressVolume = 0.25f;
        [SerializeField, Range(0f, 1f)] private float releaseVolume = 0.18f;

        private void Awake()
        {
            Configure(humSource, true);
            Configure(sfxSource, false);
        }

        private void OnEnable()
        {
            if (game != null)
            {
                game.HoldChanged += HandleHoldChanged;
            }
        }

        private void OnDisable()
        {
            if (game != null)
            {
                game.HoldChanged -= HandleHoldChanged;
            }
        }

        private void Update()
        {
            if (game == null || humSource == null)
            {
                return;
            }

            float charge = game.Charge;
            humSource.volume = charge * humMaxVolume;
            humSource.pitch = Mathf.Lerp(0.8f, 1.7f, charge);

            if (!game.IsHeld && charge <= 0.001f && humSource.isPlaying)
            {
                humSource.Stop();
            }
        }

        private void HandleHoldChanged(bool held)
        {
            if (held)
            {
                background?.StartPlayback();
                if (humSource != null && humSource.clip != null && !humSource.isPlaying)
                {
                    humSource.Play();
                }
                PlayOneShot(pressClip, pressVolume);
            }
            else
            {
                PlayOneShot(releaseClip, releaseVolume);
            }
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip, volume);
            }
        }

        private static void Configure(AudioSource source, bool loop)
        {
            if (source == null)
            {
                return;
            }

            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.volume = loop ? 0f : 1f;
        }
    }
}
