using DevoidEngine.Core;
using System.Numerics;

namespace DevoidEngine.UI.ThemeSystem.Styleboxes
{
    public class StyleBoxTexture : StyleBox
    {
        public required Texture Texture;
        public Vector4 Modulate;
        public int MarginLeft;
        public int MarginRight;
        public int MarginTop;
        public int MarginBottom;

        public bool TileCenter = false;
    }
}