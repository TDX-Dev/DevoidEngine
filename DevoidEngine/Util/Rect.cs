using System.Numerics;

namespace DevoidEngine.Util
{
    public struct Rect
    {
        public Vector2 Position;
        public Vector2 Size;

        public Rect() { }
        public Rect(Vector2 position, Vector2 size)
        {
            Position = position;
            Size = size;
        }

        public readonly bool Contains(Vector2 value)
        {
            if (value.X > Position.X && value.Y > Position.Y)
            {
                if (value.X < Size.X && value.Y < Size.Y)
                {
                    return true;
                }
            }
            return false;

        }

        public readonly Rect Intersection(Rect other)
        {
            Vector2 min = Vector2.Max(Position, other.Position);
            Vector2 max = Vector2.Min(Position + Size, other.Position + other.Size);

            return new Rect(min, Vector2.Max(Vector2.Zero, max - min));
        }
    }
}
