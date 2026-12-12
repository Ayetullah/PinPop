using UnityEngine;

namespace PinPop
{
    internal static class BowlingLane
    {
        public const int BallLayer = 29, GrassLayer = 30;
        public const float GrassHeight = -1.25f;
        public const float LaunchZ = -11.4f;
        public const float Front = LaunchZ - BowlingBall.Radius - .06f, Back = .9f, HalfWidth = 4.2f;
        public const float PinDeckFront = -3.4f, PinDeckBack = .4f;

        public static bool Contains(Vector3 point) =>
            Mathf.Abs(point.x) <= HalfWidth && point.z >= Front && point.z <= Back;
    }
}
