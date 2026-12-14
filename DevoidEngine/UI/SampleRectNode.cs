using DevoidEngine.InputSystem;
using DevoidEngine.UI.ThemeSystem;
using DevoidEngine.Util;
using System.Numerics;

namespace DevoidEngine.UI
{
    public class SampleRectNode : UIFlexboxNode
    {
        public override string TypeName => "SampleRectNode";

        public Vector4 PreferredColor = Colors.YellowishOrange;

        public override void Draw()
        {
            DrawRect(Rect, GetColor(StyleKeys.Background));
        }

        public override void OnMouseScrollEvent(ref InputEvent e)
        {
            PositionOffset = new(0, PositionOffset.Y + e.Value);
            e.Consumed = true;
        }
    }
}