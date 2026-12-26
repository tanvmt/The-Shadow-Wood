using UnityEngine;

namespace TheShadowWood.Environment.Doors
{
    public static class DoorSwing
    {
        // Returns the angle sign that moves the leaf away from the viewer.
        // A positive angle around the axis moves the leaf along Cross(axis, leaf).
        public static float AwayFrom(Vector3 axis, Vector3 leaf, Vector3 toViewer)
        {
            Vector3 positiveMotion = Vector3.Cross(axis, leaf);
            return Vector3.Dot(positiveMotion, toViewer) > 0f ? -1f : 1f;
        }
    }
}
