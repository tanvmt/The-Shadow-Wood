using System.Collections.Generic;
using TheShadowWood.Core.Audio;
using UnityEngine;

namespace TheShadowWood.Environment.Tests
{
    public sealed class FakeAudioService : IAudioService
    {
        public List<(AudioCue Cue, Vector3 Position)> PlaysAt { get; } = new List<(AudioCue, Vector3)>();

        public AudioHandle Play(AudioCue cue, float volumeScale = 1f, float fadeIn = 0f)
        {
            return AudioHandle.None;
        }

        public AudioHandle PlayAt(AudioCue cue, Vector3 position, float volumeScale = 1f, float fadeIn = 0f)
        {
            PlaysAt.Add((cue, position));
            return AudioHandle.None;
        }

        public AudioHandle PlayAttached(AudioCue cue, Transform target, float volumeScale = 1f, float fadeIn = 0f)
        {
            return AudioHandle.None;
        }

        public bool IsPlaying(AudioHandle handle)
        {
            return false;
        }

        public void Stop(AudioHandle handle, float fadeOut = 0f)
        {
        }
    }
}
