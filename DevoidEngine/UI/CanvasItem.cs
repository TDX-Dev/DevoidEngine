using DevoidEngine.Core;
using DevoidEngine.Nodes;
using DevoidEngine.UI.Text;
using DevoidEngine.Util;
using DevoidGPU;
using System.Numerics;

namespace DevoidEngine.UI
{
    public class CanvasItem : Node
    {
        internal readonly RID id;

        public bool ClipContents { get; set; } = false;
        public Rect? ClipRect
        {
            get
            {
                if (clipRect == null)
                    return null;

                if (parent?.ClipRect is Rect parentClip)
                    return clipRect.Value.Intersection(parentClip);

                return clipRect;
            }
            set => clipRect = value;
        }


        public bool Visible
        {
            get => visible && (parent?.Visible ?? true);
            set
            {
                if (visible == value)
                    return;

                visible = value;
                Engine.Renderer.CanvasRenderer.SetVisibility(id, value);
            }
        }

        private bool visible = true;
        private CanvasItem? parent;
        private Rect? clipRect;
        private Mesh? textMesh;

        public CanvasItem()
        {
            id = Engine.Renderer.CanvasRenderer.RegisterCanvasItem(this);
            QueueCanvasItemRedraw();
        }
        public void QueueCanvasItemRedraw()
        {
            Engine.Renderer.CanvasRenderer.MarkItemDirty(id);
        }
        public void SetCanvasItemParent(CanvasItem? parent)
        {
            Engine.Renderer.CanvasRenderer.SetParentCanvasItem(id, parent);
            this.parent = parent;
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
        public void DrawRectStyled(Rect rect, Vector4 color, Vector4 borderColor, int borderWidth, Vector4 borderRadius)
        {
            Engine.Renderer.CanvasRenderer.AddDrawCommand(id, new DrawSolidRectCommand()
            {
                Rect = rect,
                Color = color,
                BorderColor = borderColor,
                BorderWidth = borderWidth,
                CornerRadius = borderRadius
            });
        }

        public void DrawRectTextured(Rect rect, Texture texture, Vector4 modulate)
        {
            Engine.Renderer.CanvasRenderer.AddDrawCommand(id, new DrawTexturedRectCommand()
            {
                Rect = rect,
                Texture = texture,
                Modulate = modulate,
            });
        }
        public void DrawBorderRect(Rect rect, Vector4? color = null)
        {
            Engine.Renderer.CanvasRenderer.AddDrawCommand(id, new DrawSolidRectCommand()
            {
                Rect = rect,
                Color = Colors.Transparent,
                BorderWidth = 2,
                BorderColor = color ?? Colors.White,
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

            textMesh ??= new Mesh(ResourceUsage.Dynamic);

            TextMeshBuilder.Build(font, layout, fontSize, textMesh);

            Engine.Renderer.CanvasRenderer.AddDrawCommand(id, new DrawTextCommand()
            {
                Rect = rect,
                TextMesh = textMesh,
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

        public void DestroyCanvasItem()
        {
            Engine.Renderer.CanvasRenderer.UnregisterCanvasItem(id);
            textMesh?.Dispose();
            textMesh = null;
        }
    }
}
