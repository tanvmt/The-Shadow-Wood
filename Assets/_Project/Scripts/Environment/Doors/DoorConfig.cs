using DG.Tweening;
using TheShadowWood.Core.Audio;
using UnityEngine;

namespace TheShadowWood.Environment.Doors
{
    [CreateAssetMenu(menuName = "The Shadow Wood/Environment/Door Config", fileName = "DoorConfig")]
    public sealed class DoorConfig : ScriptableObject
    {
        [Header("Motion")]
        [SerializeField, Range(1f, 180f)] private float openAngle = 95f;
        [SerializeField, Range(1f, 60f)] private float ajarAngle = 12f;
        [Tooltip("0 snaps instantly.")]
        [SerializeField, Min(0f)] private float duration = 0.9f;
        [SerializeField] private Ease ease = Ease.OutCubic;

        [Header("Audio")]
        [SerializeField] private AudioCue openCue;
        [SerializeField] private AudioCue closeCue;
        [SerializeField] private AudioCue lockedCue;
        [SerializeField] private AudioCue unlockCue;
        [SerializeField] private AudioCue ajarCue;

        public float OpenAngle => openAngle;
        public float AjarAngle => ajarAngle;
        public float Duration => duration;
        public Ease Ease => ease;
        public AudioCue OpenCue => openCue;
        public AudioCue CloseCue => closeCue;
        public AudioCue LockedCue => lockedCue;
        public AudioCue UnlockCue => unlockCue;
        public AudioCue AjarCue => ajarCue;
    }
}
