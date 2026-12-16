using System.Numerics;

namespace DevoidEngine.UI
{
    public class UICanvasItemEntry
    {
        public CanvasItem Item = null!;
        public CanvasItem? Parent = null!;
        public Matrix4x4 Transform = Matrix4x4.Identity;
        public int ZIndex = 0;
        public Vector4 Modulate = Vector4.One;
        public bool Visibility = true;
        public List<IUIDrawCommand> Commands = [];

        public bool CommandsDirty = true;
        public bool IsDirty = true;
    }
}
