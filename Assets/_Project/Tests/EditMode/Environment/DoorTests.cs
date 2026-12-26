using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TheShadowWood.Core.Audio;
using TheShadowWood.Core.Items;
using TheShadowWood.Environment.Doors;
using TheShadowWood.Interaction;
using UnityEngine;
using UnityEngine.TestTools;

namespace TheShadowWood.Environment.Tests
{
    public sealed class DoorTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private readonly List<Object> _created = new List<Object>();

        private FakeAudioService _audio;
        private FakeInventoryService _inventory;
        private FakeSubtitleService _subtitles;
        private ItemDefinition _key;
        private DoorConfig _config;
        private AudioCue _openCue;
        private AudioCue _closeCue;
        private AudioCue _lockedCue;
        private AudioCue _unlockCue;
        private AudioCue _ajarCue;
        private GameObject _root;
        private Transform _hinge;
        private Transform _leaf;
        private Door _door;

        [SetUp]
        public void SetUp()
        {
            _audio = new FakeAudioService();
            _inventory = new FakeInventoryService();
            _subtitles = new FakeSubtitleService();
            _key = Track(ScriptableObject.CreateInstance<ItemDefinition>());
            _openCue = Track(ScriptableObject.CreateInstance<AudioCue>());
            _closeCue = Track(ScriptableObject.CreateInstance<AudioCue>());
            _lockedCue = Track(ScriptableObject.CreateInstance<AudioCue>());
            _unlockCue = Track(ScriptableObject.CreateInstance<AudioCue>());
            _ajarCue = Track(ScriptableObject.CreateInstance<AudioCue>());
            _config = Track(ScriptableObject.CreateInstance<DoorConfig>());
            Set(_config, "openAngle", 90f);
            Set(_config, "ajarAngle", 10f);
            Set(_config, "duration", 0f);
            Set(_config, "openCue", _openCue);
            Set(_config, "closeCue", _closeCue);
            Set(_config, "lockedCue", _lockedCue);
            Set(_config, "unlockCue", _unlockCue);
            Set(_config, "ajarCue", _ajarCue);

            _root = Track(new GameObject("Door"));
            _hinge = new GameObject("Hinge").transform;
            _hinge.SetParent(_root.transform, false);
            _hinge.localPosition = new Vector3(-0.5f, 0f, 0f);
            _leaf = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            _leaf.SetParent(_hinge, false);
            _leaf.localPosition = new Vector3(0.5f, 1f, 0f);

            _door = _root.AddComponent<Door>();
            Set(_door, "config", _config);
            Set(_door, "hinge", _hinge);
            _door.Construct(_audio, _inventory, _subtitles);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        [TestCase(2f)]
        [TestCase(-2f)]
        public void Interact_OpensAwayFromPlayer(float playerZ)
        {
            InteractionResult result = _door.Interact(ContextAt(new Vector3(0f, 1f, playerZ)));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(_door.State, Is.EqualTo(DoorState.Open));
            Assert.That(_leaf.position.z * playerZ, Is.LessThan(0f));
        }

        [Test]
        public void Interact_PlaysOpenCueAtHinge()
        {
            _door.Interact(ContextAt(Vector3.forward * 2f));

            Assert.That(_audio.PlaysAt.Count, Is.EqualTo(1));
            Assert.That(_audio.PlaysAt[0].Cue, Is.SameAs(_openCue));
            Assert.That(_audio.PlaysAt[0].Position, Is.EqualTo(_hinge.position));
        }

        [Test]
        public void SecondInteract_ClosesBackToAuthoredRotation()
        {
            _hinge.localRotation = Quaternion.Euler(0f, 30f, 0f);
            Quaternion authored = _hinge.localRotation;

            _door.Interact(ContextAt(Vector3.forward * 2f));
            _door.Interact(ContextAt(Vector3.forward * 2f));

            Assert.That(_door.State, Is.EqualTo(DoorState.Closed));
            Assert.That(Quaternion.Angle(_hinge.localRotation, authored), Is.LessThan(0.01f));
            Assert.That(_audio.PlaysAt[1].Cue, Is.SameAs(_closeCue));
        }

        [Test]
        public void Prompt_FollowsState()
        {
            Assert.That(_door.Prompt, Is.EqualTo("Open"));

            _door.Open();

            Assert.That(_door.Prompt, Is.EqualTo("Close"));
        }

        [Test]
        public void ScriptedOpen_OnlyChangesStateOnce()
        {
            Assert.That(_door.Open(), Is.True);
            Assert.That(_door.Open(), Is.False);
            Assert.That(_audio.PlaysAt.Count, Is.EqualTo(1));
            Assert.That(Quaternion.Angle(_hinge.localRotation, Quaternion.identity), Is.EqualTo(90f).Within(0.01f));
        }

        [Test]
        public void StartOpen_IsAlreadyOpenWithoutSound()
        {
            Set(_door, "startState", DoorState.Open);

            Assert.That(_door.Open(), Is.False);
            Assert.That(_door.State, Is.EqualTo(DoorState.Open));
            Assert.That(Quaternion.Angle(_hinge.localRotation, Quaternion.identity), Is.EqualTo(90f).Within(0.01f));
            Assert.That(_audio.PlaysAt, Is.Empty);
        }

        [Test]
        public void MissingConfig_LogsErrorAndBlocksInteraction()
        {
            Set(_door, "config", null);
            LogAssert.Expect(LogType.Error, "Door: Door needs a config and a hinge.");

            Assert.That(_door.CanInteract(ContextAt(Vector3.forward)), Is.False);
            Assert.That(_door.Open(), Is.False);
        }

        [Test]
        public void Locked_WithoutKey_RattlesAndShowsMessage()
        {
            LockWithKey();

            InteractionResult result = _door.Interact(ContextAt(Vector3.forward * 2f));

            Assert.That(result.Succeeded, Is.False);
            Assert.That(_door.State, Is.EqualTo(DoorState.Locked));
            Assert.That(_audio.PlaysAt[0].Cue, Is.SameAs(_lockedCue));
            Assert.That(_subtitles.Lines, Is.EqualTo(new[] { "It's locked." }));
            Assert.That(LeafAngle(), Is.LessThan(0.01f));
        }

        [Test]
        public void Locked_WithKey_UnlocksThenOpensAndKeepsKey()
        {
            LockWithKey();
            Assert.That(_door.Prompt, Is.EqualTo("Open"));

            _inventory.TryAdd(_key);
            Assert.That(_door.Prompt, Is.EqualTo("Unlock"));

            Assert.That(_door.Interact(ContextAt(Vector3.forward * 2f)).Succeeded, Is.True);
            Assert.That(_door.State, Is.EqualTo(DoorState.Closed));
            Assert.That(_audio.PlaysAt[0].Cue, Is.SameAs(_unlockCue));
            Assert.That(LeafAngle(), Is.LessThan(0.01f));

            _door.Interact(ContextAt(Vector3.forward * 2f));
            Assert.That(_door.State, Is.EqualTo(DoorState.Open));
            Assert.That(_inventory.Has(_key), Is.True);
            Assert.That(_subtitles.Lines, Is.Empty);
        }

        [Test]
        public void Locked_WithoutRequiredItem_OnlyScriptUnlocks()
        {
            Set(_door, "startState", DoorState.Locked);
            _inventory.TryAdd(_key);

            Assert.That(_door.Interact(ContextAt(Vector3.forward * 2f)).Succeeded, Is.False);
            Assert.That(_door.Unlock(), Is.True);
            Assert.That(_door.State, Is.EqualTo(DoorState.Closed));
        }

        [Test]
        public void SetAjar_OnLockedDoor_SwingsSlightlyOnce()
        {
            LockWithKey();

            Assert.That(_door.SetAjar(), Is.True);
            Assert.That(_door.SetAjar(), Is.False);
            Assert.That(_door.State, Is.EqualTo(DoorState.Ajar));
            Assert.That(LeafAngle(), Is.EqualTo(10f).Within(0.01f));
            Assert.That(_audio.PlaysAt.Count, Is.EqualTo(1));
            Assert.That(_audio.PlaysAt[0].Cue, Is.SameAs(_ajarCue));
        }

        [TestCase(2f)]
        [TestCase(-2f)]
        public void Ajar_OpensOnTheSameSideWhereverThePlayerStands(float playerZ)
        {
            _door.SetAjar();
            float ajarSide = _leaf.position.z;

            _door.Interact(ContextAt(new Vector3(0f, 1f, playerZ)));

            Assert.That(_door.State, Is.EqualTo(DoorState.Open));
            Assert.That(LeafAngle(), Is.EqualTo(90f).Within(0.01f));
            Assert.That(_leaf.position.z * ajarSide, Is.GreaterThan(0f));
        }

        [Test]
        public void SetAjar_WhenOpen_LeavesDoorOpen()
        {
            _door.Open();

            Assert.That(_door.SetAjar(), Is.False);
            Assert.That(LeafAngle(), Is.EqualTo(90f).Within(0.01f));
        }

        [Test]
        public void StartAjar_IsAlreadyAjarWithoutSound()
        {
            Set(_door, "startState", DoorState.Ajar);

            Assert.That(_door.SetAjar(), Is.False);
            Assert.That(LeafAngle(), Is.EqualTo(10f).Within(0.01f));
            Assert.That(_audio.PlaysAt, Is.Empty);
        }

        [Test]
        public void EmptyLockedMessage_KeepsCurrentSubtitle()
        {
            LockWithKey();
            Set(_door, "lockedMessage", string.Empty);

            _door.Interact(ContextAt(Vector3.forward * 2f));

            Assert.That(_subtitles.Lines, Is.Empty);
        }

        private void LockWithKey()
        {
            Set(_door, "startState", DoorState.Locked);
            Set(_door, "requiredItem", _key);
        }

        private float LeafAngle()
        {
            return Quaternion.Angle(_hinge.localRotation, Quaternion.identity);
        }

        private InteractionContext ContextAt(Vector3 position)
        {
            GameObject player = Track(new GameObject("Player"));
            player.transform.position = position;
            return new InteractionContext(player, null, default);
        }

        private T Track<T>(T created) where T : Object
        {
            _created.Add(created);
            return created;
        }

        private static void Set(object target, string field, object value)
        {
            FieldInfo info = target.GetType().GetField(field, Private);
            Assert.That(info, Is.Not.Null, $"Missing field {field}");
            info.SetValue(target, value);
        }
    }
}
