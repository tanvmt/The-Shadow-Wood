using NUnit.Framework;
using TheShadowWood.Environment.Doors;
using UnityEngine;

namespace TheShadowWood.Environment.Tests
{
    public sealed class DoorSwingTests
    {
        [TestCase(1f)]
        [TestCase(-1f)]
        public void AwayFrom_MovesLeafAwayFromViewer(float viewerSide)
        {
            Vector3 leaf = Vector3.right;
            Vector3 toViewer = Vector3.forward * viewerSide;

            float sign = DoorSwing.AwayFrom(Vector3.up, leaf, toViewer);
            Vector3 swungLeaf = Quaternion.Euler(0f, 10f * sign, 0f) * leaf;

            Assert.That(Vector3.Dot(swungLeaf, toViewer), Is.LessThan(0f));
        }
    }
}
