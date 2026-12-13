using DevoidEngine.Core;
using DevoidEngine.UI.Text;
using DevoidEngine.UI.ThemeSystem.Styleboxes;
using System.Numerics;

namespace DevoidEngine.UI.ThemeSystem
{
    class ThemeTypeData
    {
        public Dictionary<string, Vector4> Colors = [];
        // Painful to look at.
        public Dictionary<string, object> Constants = [];
        public Dictionary<string, Font> Fonts = [];
        public Dictionary<string, int> FontSizes = [];
        public Dictionary<string, Texture> Icons = [];
        public Dictionary<string, StyleBox> StyleBoxes = [];
    }
}