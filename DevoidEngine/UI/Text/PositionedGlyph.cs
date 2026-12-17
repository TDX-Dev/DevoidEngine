using System.Numerics;

namespace DevoidEngine.UI.Text
{
    public struct PositionedGlyph
    {
        public Glyph Glyph;
        public Vector2 Position;
        public int CharacterIndex;
        public float Advance;
    }
}