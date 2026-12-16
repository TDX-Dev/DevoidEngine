using DevoidEngine.UI.ThemeSystem;

namespace DevoidEngine.UI
{
    public class UIColorRectNode : UIFlexboxNode
    {
        public override string TypeName => "ColorRectNode";

        public override void Draw()
        {
            DrawRect(Rect, GetColor(StyleKeys.Background));
        }
    }
}