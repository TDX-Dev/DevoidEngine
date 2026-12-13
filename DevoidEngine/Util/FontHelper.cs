using DevoidEngine.Core;
using DevoidEngine.UI.Text;
using DevoidGPU;
using MessagePack;
using SharpFont;
using System.Runtime.InteropServices;

namespace DevoidEngine.Util
{
    [MessagePackObject]
    public class FontImportSettings
    {
        public const int CurrentVersion = 0;
        [Key(0)]
        public float PixelRange = 16f;

        [Key(1)]
        public uint SourceGlyphSize = 128;
        [Key(2)]
        public FontEncodingTypes FontEncoding = FontEncodingTypes.Unicode;
        [Key(3)]
        public FontCharacterSet CharacterSet = FontCharacterSet.ASCII;
        [Key(4)]
        public string Characters = "";
        [Key(5)]
        public int SuperSampleScale = 4;
    }

    public static class FontHelper
    {
        static Library freetypeLibrary = null!;

        public static Font LoadFont(string path, FontImportSettings settings)
        {
            freetypeLibrary ??= new Library();
            using Face fontFace = new(freetypeLibrary, path);

            uint scale = (uint)settings.SuperSampleScale;

            fontFace.SetPixelSizes(0, settings.SourceGlyphSize * scale);

            switch (settings.FontEncoding)
            {
                case FontEncodingTypes.Unicode:
                    fontFace.SelectCharmap(SharpFont.Encoding.Unicode);
                    break;
            }

            List<GlyphData> glyphs = LoadGlyphs(fontFace, settings);

            Parallel.ForEach(glyphs, glyph =>
            {
                glyph.SDF = SDFGenerator.Generate(
                    glyph.Bitmap,
                    glyph.Width,
                    glyph.Height,
                    glyph.Pitch,
                    (int)settings.PixelRange + 2,
                    (int)settings.PixelRange,
                    settings.SuperSampleScale);

                glyph.BearingX /= scale;
                glyph.BearingY /= scale;
                glyph.Advance /= scale;

                glyph.Bitmap = [];
                glyph.Width = 0;
                glyph.Height = 0;
            });

            FontAtlas atlas = FontAtlasPacker.Build(glyphs);

            Font font = new()
            {
                ReferenceSize = settings.SourceGlyphSize,
                Ascent = fontFace.Size.Metrics.Ascender.ToSingle() / scale,
                Descent = fontFace.Size.Metrics.Descender.ToSingle() / scale,
                LineHeight = fontFace.Size.Metrics.Height.ToSingle() / scale,
                SDFPixelRange = (int)settings.PixelRange,

                FontAtlasTexture = Texture.Create2D(
                    atlas.Width,
                    atlas.Height,
                    TextureFormat.R8UNorm,
                    TextureUsage.ShaderResource
                )
            };

            font.FontAtlasTexture.GPU.Update(atlas.Pixels);

            foreach (GlyphData glyphData in atlas.Glyphs)
            {
                UI.Text.Glyph glyph = new()
                {
                    Codepoint = glyphData.Codepoint,
                    Advance = glyphData.Advance,
                    BearingX = glyphData.BearingX,
                    BearingY = glyphData.BearingY,

                    Width = glyphData.SDF.Width - glyphData.SDF.Padding * 2,
                    Height = glyphData.SDF.Height - glyphData.SDF.Padding * 2,

                    UVMin = glyphData.UVMin,
                    UVMax = glyphData.UVMax
                };

                font.Glyphs.Add(glyph.Codepoint, glyph);
            }

            if (fontFace.HasKerning)
            {
                foreach (GlyphData left in glyphs)
                {
                    foreach (GlyphData right in glyphs)
                    {
                        FTVector26Dot6 delta = fontFace.GetKerning(
                            left.GlyphIndex,
                            right.GlyphIndex,
                            KerningMode.Default);

                        float amount = delta.X.ToSingle();

                        if (amount != 0)
                        {
                            font.Kerning.Add(
                                (left.Codepoint, right.Codepoint),
                                amount / settings.SuperSampleScale);
                        }
                    }
                }
            }

            return font;
        }

        private static List<GlyphData> LoadGlyphs(Face face, FontImportSettings settings)
        {
            List<GlyphData> glyphs = [];

            switch (settings.CharacterSet)
            {
                case FontCharacterSet.ASCII:
                    LoadRange(face, glyphs, 32, 126);
                    break;

                case FontCharacterSet.Latin1:
                    LoadRange(face, glyphs, 32, 255);
                    break;

                case FontCharacterSet.Custom:
                    LoadCharacters(face, glyphs, settings.Characters);
                    break;

                case FontCharacterSet.EntireFont:
                    LoadEntireFont(face, glyphs);
                    break;
            }

            return glyphs;
        }

        private static void LoadRange(Face face, List<GlyphData> glyphs, uint first, uint last)
        {
            for (uint codepoint = first; codepoint <= last; codepoint++)
            {
                GlyphData? glyph = LoadGlyph(face, codepoint);

                if (glyph != null)
                    glyphs.Add(glyph);
            }
        }

        private static void LoadCharacters(Face face, List<GlyphData> glyphs, string characters)
        {
            foreach (char character in characters)
            {
                GlyphData? glyph = LoadGlyph(face, character);

                if (glyph != null)
                    glyphs.Add(glyph);
            }
        }

        private static void LoadEntireFont(Face face, List<GlyphData> glyphs)
        {
            uint character = face.GetFirstChar(out uint glyphIndex);

            while (glyphIndex != 0)
            {
                GlyphData? glyph = LoadGlyph(face, character);

                if (glyph != null)
                    glyphs.Add(glyph);

                character = face.GetNextChar(character, out glyphIndex);
            }
        }

        private static GlyphData? LoadGlyph(Face face, uint codepoint)
        {
            uint glyphIndex = face.GetCharIndex(codepoint);

            if (glyphIndex == 0)
                return null;

            face.LoadChar(codepoint, LoadFlags.Render, LoadTarget.Normal);

            GlyphSlot slot = face.Glyph;

            GlyphData glyph = new()
            {
                Codepoint = codepoint,
                GlyphIndex = glyphIndex,

                Width = slot.Bitmap.Width,
                Height = slot.Bitmap.Rows,
                Pitch = slot.Bitmap.Pitch,

                Advance = slot.Advance.X.ToSingle(),

                BearingX = slot.BitmapLeft,
                BearingY = slot.BitmapTop,
            };

            if (slot.Bitmap.Width > 0 && slot.Bitmap.Rows > 0)
            {
                byte[] bitmap = new byte[slot.Bitmap.Width * slot.Bitmap.Rows];

                for (int y = 0; y < slot.Bitmap.Rows; y++)
                {
                    Marshal.Copy(
                        slot.Bitmap.Buffer + y * slot.Bitmap.Pitch,
                        bitmap,
                        y * slot.Bitmap.Width,
                        slot.Bitmap.Width
                    );

                    // Continue copying the remaining rows.
                }

                glyph.Bitmap = bitmap;
            }
            else
            {
                glyph.Bitmap = [];
            }

            return glyph;
        }
    }
}