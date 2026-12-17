using System.Numerics;

namespace DevoidEngine.UI.Text
{
    public sealed class TextLayoutResult
    {
        public readonly List<PositionedGlyph> Glyphs = [];
        public readonly List<int> LineStarts = [];
        public readonly List<float> LineWidths = [];
        public readonly List<int> LineCharacterStarts = [];
        public readonly List<int> LineCharacterEnds = [];
        public readonly List<float> LinePositionsY = [];

        public float Width;
        public float Height;
        public int LineCount;

        public void Clear()
        {
            Glyphs.Clear();
            LineStarts.Clear();
            LineWidths.Clear();
            LineCharacterStarts.Clear();
            LineCharacterEnds.Clear();
            LinePositionsY.Clear();

            Width = 0;
            Height = 0;
            LineCount = 0;
        }

        public Vector2 GetCaretPosition(int characterIndex)
        {
            if (LineCount == 0)
                return Vector2.Zero;

            for (int line = 0; line < LineCount; line++)
            {
                int start = LineCharacterStarts[line];
                int end = LineCharacterEnds[line];

                if (characterIndex < start || characterIndex > end)
                    continue;

                int glyphStart = LineStarts[line];
                int glyphEnd = line + 1 < LineCount ? LineStarts[line + 1] : Glyphs.Count;

                for (int i = glyphStart; i < glyphEnd; i++)
                {
                    PositionedGlyph glyph = Glyphs[i];

                    if (glyph.CharacterIndex == characterIndex)
                        return glyph.Position;
                }

                for (int i = glyphEnd - 1; i >= glyphStart; i--)
                {
                    PositionedGlyph glyph = Glyphs[i];

                    if (glyph.CharacterIndex >= 0)
                        return new Vector2(glyph.Position.X + glyph.Advance, glyph.Position.Y);
                }

                return new Vector2(0, LinePositionsY[line]);
            }

            int lastLine = LineCount - 1;
            int lastGlyph = Glyphs.Count - 1;

            if (lastGlyph >= 0 && Glyphs[lastGlyph].CharacterIndex >= 0)
            {
                PositionedGlyph glyph = Glyphs[lastGlyph];
                return new Vector2(glyph.Position.X + glyph.Advance, glyph.Position.Y);
            }

            return new Vector2(0, LinePositionsY[lastLine]);
        }
    }
}