using System;
using UnityEngine;

namespace HoldShift.Audio
{
    [CreateAssetMenu(fileName = "AmbientPlaylist", menuName = "HoldShift/Audio/Ambient Playlist")]
    public sealed class AmbientPlaylistDefinition : ScriptableObject
    {
        [SerializeField] private AudioClip[] tracks = Array.Empty<AudioClip>();
        [SerializeField, Range(0f, 1f)] private float volume = 0.32f;
        [SerializeField, Min(0f)] private float fadeInSeconds = 1.5f;
        [SerializeField, Range(0f, 2f)] private float switchFadeDuration = 0.25f;

        public AudioClip[] Tracks => tracks;
        public float Volume => volume;
        public float FadeInSeconds => fadeInSeconds;
        public float SwitchFadeDuration => switchFadeDuration;
    }
}
