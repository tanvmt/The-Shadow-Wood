using NUnit.Framework;
using TheShadowWood.Environment.Doors;

namespace TheShadowWood.Environment.Tests
{
    public sealed class DoorLogicTests
    {
        [Test]
        public void StartsInGivenState()
        {
            Assert.That(new DoorLogic(DoorState.Open).State, Is.EqualTo(DoorState.Open));
        }

        [Test]
        public void Interact_TogglesOpenAndClosed()
        {
            DoorLogic logic = new DoorLogic(DoorState.Closed);

            Assert.That(logic.Interact(hasKey: false), Is.EqualTo(DoorTransition.Opened));
            Assert.That(logic.State, Is.EqualTo(DoorState.Open));
            Assert.That(logic.Interact(hasKey: false), Is.EqualTo(DoorTransition.Closed));
            Assert.That(logic.State, Is.EqualTo(DoorState.Closed));
        }

        [Test]
        public void Open_WhenAlreadyOpen_DoesNothing()
        {
            DoorLogic logic = new DoorLogic(DoorState.Open);

            Assert.That(logic.Open(), Is.EqualTo(DoorTransition.None));
            Assert.That(logic.State, Is.EqualTo(DoorState.Open));
        }

        [Test]
        public void Close_WhenAlreadyClosed_DoesNothing()
        {
            DoorLogic logic = new DoorLogic(DoorState.Closed);

            Assert.That(logic.Close(), Is.EqualTo(DoorTransition.None));
            Assert.That(logic.State, Is.EqualTo(DoorState.Closed));
        }

        [Test]
        public void Locked_WithoutKey_StaysLocked()
        {
            DoorLogic logic = new DoorLogic(DoorState.Locked);

            Assert.That(logic.Interact(hasKey: false), Is.EqualTo(DoorTransition.LockHeld));
            Assert.That(logic.State, Is.EqualTo(DoorState.Locked));
        }

        [Test]
        public void Locked_WithKey_UnlocksThenOpens()
        {
            DoorLogic logic = new DoorLogic(DoorState.Locked);

            Assert.That(logic.Interact(hasKey: true), Is.EqualTo(DoorTransition.Unlocked));
            Assert.That(logic.State, Is.EqualTo(DoorState.Closed));
            Assert.That(logic.Interact(hasKey: true), Is.EqualTo(DoorTransition.Opened));
        }

        [Test]
        public void Close_WhenLocked_KeepsLock()
        {
            DoorLogic logic = new DoorLogic(DoorState.Locked);

            Assert.That(logic.Close(), Is.EqualTo(DoorTransition.None));
            Assert.That(logic.State, Is.EqualTo(DoorState.Locked));
        }

        [TestCase(DoorState.Closed)]
        [TestCase(DoorState.Open)]
        [TestCase(DoorState.Ajar)]
        public void Unlock_WhenNotLocked_DoesNothing(DoorState state)
        {
            DoorLogic logic = new DoorLogic(state);

            Assert.That(logic.Unlock(), Is.EqualTo(DoorTransition.None));
            Assert.That(logic.State, Is.EqualTo(state));
        }

        [TestCase(DoorState.Closed)]
        [TestCase(DoorState.Locked)]
        public void SetAjar_FromShut_LeavesAjar(DoorState state)
        {
            DoorLogic logic = new DoorLogic(state);

            Assert.That(logic.SetAjar(), Is.EqualTo(DoorTransition.LeftAjar));
            Assert.That(logic.State, Is.EqualTo(DoorState.Ajar));
        }

        [TestCase(DoorState.Open)]
        [TestCase(DoorState.Ajar)]
        public void SetAjar_WhenAlreadyOpenOrAjar_DoesNothing(DoorState state)
        {
            DoorLogic logic = new DoorLogic(state);

            Assert.That(logic.SetAjar(), Is.EqualTo(DoorTransition.None));
            Assert.That(logic.State, Is.EqualTo(state));
        }

        [Test]
        public void Ajar_InteractOpens_CloseShuts()
        {
            Assert.That(new DoorLogic(DoorState.Ajar).Interact(hasKey: false), Is.EqualTo(DoorTransition.Opened));
            Assert.That(new DoorLogic(DoorState.Ajar).Close(), Is.EqualTo(DoorTransition.Closed));
        }
    }
}
