using System.Numerics;

namespace DevoidEngine.Util
{
    public static class Colors
    {
        public static Vector4 Black => new(0, 0, 0, 1);
        public static Vector4 White => new(1, 1, 1, 1);
        public static Vector4 Transparent => new(0, 0, 0, 0);

        public static Vector4 YellowishOrange => new(1, 0.627f, 0, 1);
        public static Vector4 CharcoalBlue => new(0.14901f, 0.2745f, 0.3254f, 1f);
        public static Vector4 SandyBrown => new(0.957f, 0.635f, 0.380f, 1f);
        public static Vector4 OliveGreen => new(0.3765f, 0.4235f, 0.2196f, 1f);
        public static Vector4 BlueprintBlue => new(0.2902f, 0.4275f, 0.8980f, 1f);
        public static Vector4 BlueprintLightBlue => new(0.388f, 0.525f, 0.945f, 1f);
        public static Vector4 DarkGrayInput => new(0.133333f, 0.125490f, 0.129412f, 1f);
    }
}
