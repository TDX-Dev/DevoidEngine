using DevoidEngine.Core;
using DevoidEngine.Util;
using System.Numerics;

namespace DevoidEngine.UI
{
    public interface IUIDrawCommand
    {
        public Rect Rect { get; set; }
    }

    public struct DrawSolidRectCommand : IUIDrawCommand
    {
        public Rect Rect { get; set; }
        public Vector4 Color;
        public Vector4 BorderColor;
        public Vector4 CornerRadius;
        public float BorderWidth;
    }

    public struct DrawTexturedRectCommand : IUIDrawCommand
    {
        public Rect Rect { get; set; }
        public Texture Texture;
        public Vector4 Modulate;
    }

    public struct DrawTextCommand : IUIDrawCommand
    {
        public Rect Rect { get; set; }
        public Mesh TextMesh;
        public Texture FontAtlas;
        public Vector4 Color;
        public int SDFPixelRange;
    }


}
