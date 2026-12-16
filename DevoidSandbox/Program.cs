using DevoidEngine.Core;
using DevoidEngine.Logging;

namespace DevoidSandbox
{
    internal class Program
    {
        static void Main(string[] args)
        {
            ApplicationSpecification devoidAppSpec = new()
            {
                Name = "Devoid Sandbox Application",
                Api = GraphicsAPI.DX11,
                Resizable = true,
                VSync = true,
                Width = (int)(1920 / 1.5f),
                Height = (int)(1080 / 1.5f),
            };

            DevoidLog.AddSink(new ConsoleLogSink());

            Application devoidApplication = new(devoidAppSpec);

            devoidApplication.AddLayer(new PaintLayer());

            devoidApplication.Run();
        }
    }
}
