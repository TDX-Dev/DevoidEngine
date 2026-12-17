
using StbiSharp;

namespace DevoidEngine.Util
{
    public static class TextureHelper
    {
        public static (float[] Data, int Width, int Height) LoadHDR(string path)
        {
            return LoadHDR(File.ReadAllBytes(path));
        }

        public static (byte[] Data, int Width, int Height) LoadRGBA8(string path)
        {
            return LoadRGBA8(File.ReadAllBytes(path));
        }
        public static (float[] Data, int Width, int Height) LoadHDR(byte[] encodedData)
        {
            using var image = Stbi.LoadFFromMemory(encodedData, 4);

            return (image.Data.ToArray(), image.Width, image.Height);
        }

        public static (byte[] Data, int Width, int Height) LoadRGBA8(byte[] encodedData)
        {
            using var image = Stbi.LoadFromMemory(encodedData, 4);

            return (image.Data.ToArray(), image.Width, image.Height);
        }

        public static byte[] ConvertToRGBA16F(float[] pixels)
        {
            byte[] result = new byte[pixels.Length * 2];

            for (int i = 0; i < pixels.Length; i++)
            {
                ushort half = BitConverter.HalfToUInt16Bits((Half)pixels[i]);
                BitConverter.TryWriteBytes(result.AsSpan(i * 2, 2), half);
            }

            return result;
        }
    }
}
