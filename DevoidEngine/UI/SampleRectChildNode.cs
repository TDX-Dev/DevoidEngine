using DevoidEngine.Util;
using System.Numerics;

namespace DevoidEngine.UI
{
    public class SampleRectChildNode : UINode
    {
        public Vector4 PreferredColor = Colors.YellowishOrange;

        public override void Draw()
        {
            DrawRect(Rect, PreferredColor);
        }
    }
}