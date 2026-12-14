using UnityEngine;

namespace PinPop
{
    internal sealed class BowlingPull
    {
        enum Direction { Pending, Aim, Move }
        Direction direction;
        Vector2 anchor;
        bool positionOnly;

        public bool Active { get; private set; }
        public int PointerId { get; private set; } = -1;
        public float StartX { get; private set; }
        public float HorizontalTravel { get; private set; }
        public float Power { get; private set; }
        public Vector3 Origin { get; set; }
        public Vector3 AimOffset { get; private set; }
        public bool Positioning => direction == Direction.Move;

        public void Begin(Vector2 point, int pointerId, Vector3 origin, bool positionOnly)
        {
            Reset();
            Active = true;
            PointerId = pointerId;
            StartX = origin.x;
            Origin = origin;
            anchor = point;
            this.positionOnly = positionOnly;
        }

        public void Update(Vector2 point, float width, float height)
        {
            HorizontalTravel = point.x - anchor.x;
            float dx = HorizontalTravel * 600 / width;
            float dy = (anchor.y - point.y) * 1000 / height;
            float length = Mathf.Sqrt(dx * dx + dy * dy);
            bool sideways = Mathf.Abs(dx) > Mathf.Abs(dy) * 1.3f;
            if (direction == Direction.Pending && length > 12 && (sideways || !positionOnly))
                direction = sideways ? Direction.Move : Direction.Aim;
            Power = positionOnly || Positioning || direction == Direction.Pending && sideways ? 0 : Mathf.Clamp01(length / 140);
            AimOffset = Power > 0 ? new Vector3(-dx, 0, dy) * (10 / length) : Vector3.zero;
        }

        public void Reset()
        {
            Active = false;
            PointerId = -1;
            direction = Direction.Pending;
            Power = 0;
        }
    }
}
