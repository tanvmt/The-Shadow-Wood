using DG.Tweening;
using TheShadowWood.Core.Audio;
using TheShadowWood.Core.Items;
using TheShadowWood.Core.UI;
using TheShadowWood.Interaction;
using UnityEngine;
using VContainer;

namespace TheShadowWood.Environment.Doors
{
    [DisallowMultipleComponent]
    public sealed class Door : InteractableBehaviour
    {
        private const float MIN_LEAF_OFFSET_SQR = 0.0001f;
        private const float LOCKED_MESSAGE_DURATION = 2.5f;

        [Header("Door")]
        [SerializeField] private DoorConfig config;
        [Tooltip("Rotates around its local Y. Author the door closed.")]
        [SerializeField] private Transform hinge;
        [SerializeField] private DoorState startState = DoorState.Closed;
        [Tooltip("Flips the swing used when no player opens the door (start state, scripts).")]
        [SerializeField] private bool invertDefaultSwing;
        [SerializeField] private string openPrompt = "Open";
        [SerializeField] private string closePrompt = "Close";

        [Header("Lock")]
        [Tooltip("Key for a door that starts Locked. Empty means only a script can unlock it.")]
        [SerializeField] private ItemDefinition requiredItem;
        [SerializeField] private string unlockPrompt = "Unlock";
        [Tooltip("Subtitle shown when the player tries the door without the key.")]
        [SerializeField] private string lockedMessage = "It's locked.";

        private IAudioService _audio;
        private IInventoryService _inventory;
        private ISubtitleService _subtitles;
        private DoorLogic _logic;
        private Quaternion _closedRotation;
        private Vector3 _leafLocal = Vector3.right;
        private float _swing;
        private Tween _tween;

        [Inject]
        public void Construct(IAudioService audio, IInventoryService inventory, ISubtitleService subtitles)
        {
            _audio = audio;
            _inventory = inventory;
            _subtitles = subtitles;
        }

        public DoorState State => _logic != null ? _logic.State : startState;
        public bool IsMoving => _tween != null && _tween.IsActive();

        public override string Prompt
        {
            get
            {
                switch (State)
                {
                    case DoorState.Open:
                        return closePrompt;
                    case DoorState.Locked:
                        return HasKey ? unlockPrompt : openPrompt;
                    default:
                        return openPrompt;
                }
            }
        }

        private bool HasKey => _inventory != null && _inventory.Has(requiredItem);
        private bool IsSetUp => config != null && hinge != null;
        private float DefaultSwing => invertDefaultSwing ? -1f : 1f;
        private Quaternion ParentRotation => hinge.parent != null ? hinge.parent.rotation : Quaternion.identity;

        protected override void Awake()
        {
            base.Awake();
            EnsureInitialized();
        }

        // Lazy so scripts can drive a door whose Awake has not run yet (inactive parent, Edit Mode).
        private void EnsureInitialized()
        {
            if (_logic != null)
            {
                return;
            }

            _logic = new DoorLogic(startState);
            _swing = DefaultSwing;

            if (!IsSetUp)
            {
                Debug.LogError($"{name}: Door needs a config and a hinge.", this);
                return;
            }

            _closedRotation = hinge.localRotation;
            _leafLocal = FindLeafLocal();

            if (startState == DoorState.Open)
            {
                hinge.localRotation = SwungRotation(config.OpenAngle);
            }
            else if (startState == DoorState.Ajar)
            {
                hinge.localRotation = SwungRotation(config.AjarAngle);
            }
        }

        public override bool CanInteract(InteractionContext context)
        {
            return IsSetUp
                   && _audio != null
                   && _inventory != null
                   && _subtitles != null
                   && !IsMoving
                   && base.CanInteract(context);
        }

        public bool Open()
        {
            EnsureInitialized();
            if (!IsSetUp)
            {
                return false;
            }

            ChooseSwing(DefaultSwing);
            return Apply(_logic.Open());
        }

        public bool Close()
        {
            EnsureInitialized();
            return IsSetUp && Apply(_logic.Close());
        }

        public bool Unlock()
        {
            EnsureInitialized();
            return IsSetUp && Apply(_logic.Unlock());
        }

        // Also releases the lock. Does nothing once the door is open.
        public bool SetAjar()
        {
            EnsureInitialized();
            if (!IsSetUp)
            {
                return false;
            }

            ChooseSwing(DefaultSwing);
            return Apply(_logic.SetAjar());
        }

        protected override InteractionResult PerformInteraction(InteractionContext context)
        {
            EnsureInitialized();
            ChooseSwing(SwingAwayFrom(context.Interactor));

            return Apply(_logic.Interact(HasKey))
                ? InteractionResult.Success()
                : InteractionResult.Rejected(lockedMessage);
        }

        protected override void OnDisable()
        {
            KillTween(complete: true);
            base.OnDisable();
        }

        // An open or ajar leaf keeps its side, otherwise it would sweep through the frame.
        private void ChooseSwing(float swing)
        {
            if (State == DoorState.Closed || State == DoorState.Locked)
            {
                _swing = swing;
            }
        }

        // False when the door did not change state.
        private bool Apply(DoorTransition transition)
        {
            switch (transition)
            {
                case DoorTransition.Opened:
                    RotateTo(SwungRotation(config.OpenAngle));
                    PlayCue(config.OpenCue);
                    return true;
                case DoorTransition.Closed:
                    RotateTo(_closedRotation);
                    PlayCue(config.CloseCue);
                    return true;
                case DoorTransition.Unlocked:
                    PlayCue(config.UnlockCue);
                    return true;
                case DoorTransition.LeftAjar:
                    RotateTo(SwungRotation(config.AjarAngle));
                    PlayCue(config.AjarCue);
                    return true;
                case DoorTransition.LockHeld:
                    PlayCue(config.LockedCue);
                    ShowLockedMessage();
                    return false;
                default:
                    return false;
            }
        }

        private void ShowLockedMessage()
        {
            // An empty line would hide whatever subtitle is on screen.
            if (!string.IsNullOrEmpty(lockedMessage))
            {
                _subtitles.Show(lockedMessage, LOCKED_MESSAGE_DURATION);
            }
        }

        private float SwingAwayFrom(GameObject viewer)
        {
            if (viewer == null)
            {
                return DefaultSwing;
            }

            Quaternion closedWorld = ParentRotation * _closedRotation;
            return DoorSwing.AwayFrom(
                closedWorld * Vector3.up,
                closedWorld * _leafLocal,
                viewer.transform.position - hinge.position);
        }

        private Quaternion SwungRotation(float angle)
        {
            return _closedRotation * Quaternion.Euler(0f, angle * _swing, 0f);
        }

        private void RotateTo(Quaternion target)
        {
            KillTween(complete: false);

            // Edit Mode has no DOTween update loop, so tests and editor calls snap.
            if (config.Duration <= 0f || !Application.isPlaying)
            {
                hinge.localRotation = target;
                return;
            }

            _tween = hinge.DOLocalRotateQuaternion(target, config.Duration)
                .SetEase(config.Ease)
                .SetLink(gameObject);
        }

        private void KillTween(bool complete)
        {
            if (IsMoving)
            {
                _tween.Kill(complete);
            }

            _tween = null;
        }

        private void PlayCue(AudioCue cue)
        {
            if (cue != null && _audio != null)
            {
                _audio.PlayAt(cue, hinge.position);
            }
        }

        // Leaf direction in hinge space, used to pick the swing side.
        private Vector3 FindLeafLocal()
        {
            Renderer[] renderers = hinge.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return Vector3.right;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            Vector3 local = hinge.InverseTransformPoint(bounds.center);
            local.y = 0f;
            return local.sqrMagnitude > MIN_LEAF_OFFSET_SQR ? local : Vector3.right;
        }

#if UNITY_EDITOR
        // Play Mode only: in Edit Mode this would save the rotated hinge into the scene.
        [ContextMenu("Set Ajar (Play Mode)")]
        private void SetAjarFromMenu()
        {
            if (Application.isPlaying)
            {
                SetAjar();
            }
        }
#endif
    }
}
