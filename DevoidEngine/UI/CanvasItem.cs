using DevoidEngine.Core;
using DevoidEngine.Nodes;
using DevoidEngine.UI.Text;
using DevoidEngine.Util;
using System.Numerics;

namespace DevoidEngine.UI
{
    public class CanvasItem : Node
    {
        internal readonly RID id;

        public bool ClipContents { get; set; } = false;
        public Rect? ClipRect = null;

        public CanvasItem()
        {
            id = Engine.Renderer.CanvasRenderer.RegisterCanvasItem(this);
            QueueCanvasItemRedraw();
        }
        public void QueueCanvasItemRedraw()
        {
            Engine.Renderer.CanvasRenderer.MarkItemDirty(id);
        }
        public void SetRenderingTransform(Matrix4x4 transform)
        {
            Engine.Renderer.CanvasRenderer.UpdateTransform(id, transform);
        }
        public virtual void Draw() { }

        public void DrawRect(Rect rect, Vector4 color)
        {
            Engine.Renderer.CanvasRenderer.AddDrawCommand(id, new DrawSolidRectCommand()
            {
                Rect = rect,
                Color = color
            });
        }

        public void DrawBorderRect(Rect rect)
        {
            Engine.Renderer.CanvasRenderer.AddDrawCommand(id, new DrawSolidRectCommand()
            {
                Rect = rect,
                Color = Colors.Transparent,
                BorderWidth = 2,
                BorderColor = Colors.White,
            });
        }

        public void DrawText(string text, Rect rect, Font font, float fontSize, Vector4 color, TextHorizontalAlignment horizontalAlignment, TextVerticalAlignment verticalAlignment, TextOverflow overflow)
        {
            TextLayoutResult layout = new();

            TextLayoutSettings settings = new()
            {
                FontSize = fontSize,
                Overflow = overflow,
                MaxWidth = rect.Size.X,
                MaxHeight = rect.Size.Y,
                HorizontalAlignment = horizontalAlignment,
                VerticalAlignment = verticalAlignment
            };

            TextLayout.Layout(font, text, settings, layout);

            Mesh mesh = new();
            TextMeshBuilder.Build(font, layout, fontSize, mesh);


            //Console.WriteLine($"FontSize: {fontSize}");
            //Console.WriteLine($"ReferenceSize: {font.ReferenceSize}");
            //Console.WriteLine($"Scale: {fontSize / font.ReferenceSize}");
            //Console.WriteLine($"Layout: {layout.Width}x{layout.Height}");
            //Console.WriteLine($"Rect: {rect.Size}");
            //Console.WriteLine($"First glyph: {layout.Glyphs[0].Glyph.Width}x{layout.Glyphs[0].Glyph.Height}");

            Engine.Renderer.CanvasRenderer.AddDrawCommand(id, new DrawTextCommand()
            {
                Rect = rect,
                TextMesh = mesh,
                FontAtlas = font.FontAtlasTexture,
                Color = color,
                SDFPixelRange = font.SDFPixelRange
            });
        }


        public Vector2 MeasureText(string text, Font font, float fontSize, TextOverflow overflow, Vector2 constraint)
        {
            TextLayoutResult layout = new();

            TextLayoutSettings settings = new()
            {
                FontSize = fontSize,
                Overflow = overflow,
                MaxWidth = overflow == TextOverflow.None ? 0 : constraint.X,
                MaxHeight = constraint.Y,
                HorizontalAlignment = TextHorizontalAlignment.Left,
                VerticalAlignment = TextVerticalAlignment.Top
            };

            TextLayout.Layout(font, text, settings, layout);

            return new Vector2(layout.Width, layout.Height);
        }
    }
}
