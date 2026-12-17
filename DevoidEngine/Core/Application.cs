

#define PROFILING
#define DISPLAY_DEBUG_INFO

using DevoidEngine.Imgui;
using DevoidEngine.Logging;
using DevoidEngine.Rendering;
using DevoidEngine.Util;
using DevoidGPU;
using System.Numerics;

namespace DevoidEngine.Core
{
    public struct ApplicationSpecification
    {
        public string Name;

        public int Width;
        public int Height;

        public bool VSync;
        public bool Resizable;

        public GraphicsAPI Api;
    }

    public class Application
    {
        public const int EngineMajorVer = 0;
        public const int EngineMinorVer = 1;

        public WindowSurface MainWindow => _mainSurface;
        public readonly ImGuiRenderer ImguiRenderer;

        private readonly WindowSurface _mainSurface;
        private readonly List<WindowSurface> _surfaces;
        private readonly FrameTimer _frameTimer;

        private readonly LayerManager _layerManager;
        private float _deltaTimeAccumulator = 0f;
        private uint _numFrames = 0;
        private bool _isRunning = true;
        private float _systemInfoTimer;

        public Application(ApplicationSpecification specification)
        {
            _surfaces = [];
            _frameTimer = new();

            EngineConfig configuration = new()
            {
                Api = GraphicsAPI.DX11,
                RendererConfig = new RendererConfig()
                {
                    Technique = RenderTechnique.Forward
                },
                EngineVersion = new Version(EngineMajorVer, EngineMinorVer)
            };

            Engine.Initialize(configuration);

            _layerManager = new LayerManager();

            var window = new Window(new WindowSpecification
            {
                Title = specification.Name,
                Width = specification.Width,
                Height = specification.Height,
                Resizable = specification.Resizable,
                StartVisible = false,
                StartCentered = true,
                StartFocused = true,
                Vsync = specification.VSync
            });

            _mainSurface = new WindowSurface(
                window,
                Engine.GraphicsDevice,
                new SwapchainDescription()
                {
                    BufferCount = 2,
                    Format = DevoidGPU.TextureFormat.RGBA8UNorm,
                    Height = specification.Height,
                    Width = specification.Width,
                    RefreshRate = Vector2.Zero,
                    Samples = new DevoidGPU.TextureSampleDescription(1, 0),
                    VSync = specification.VSync,
                    Windowed = true
                }
            );

            _surfaces.Add(_mainSurface);

            Engine.InputSystem.UpdateInputProviderWindow(window);

            ImguiRenderer = new ImGuiRenderer();
            ImguiRenderer.Initialize(_mainSurface);
            ImguiRenderer.OnGui += () => { _layerManager.OnGUILayers(); };
            _mainSurface.OnTextInput += ImguiRenderer.OnTextInput;
            _mainSurface.OnKeyDown += _layerManager.KeyDownLayers;
            _mainSurface.OnKeyUp += _layerManager.KeyUpLayers;

            Engine.Profiler.Initialize();

            DevoidLog.Info(LogCategory.Core, "If we're here, engine initialized successfully :)");

#if DISPLAY_DEBUG_INFO
            Console.WriteLine();
            Console.WriteLine("████  █████ █   █  ███  ███ ████ \t");
            Console.WriteLine($"█   █ █     █   █ █   █  █  █   █ \tDevoid Version: {Engine.Instance.EngineVersion}");
            Console.WriteLine($"█   █ ████  █   █ █   █  █  █   █ \tRenderer: NotImpl");
            Console.WriteLine($"█   █ █      █ █  █   █  █  █   █ \tRendering Backend: {specification.Api}");
            Console.WriteLine("████  █████   █    ███  ███ ████ \t");
            Console.WriteLine();
#endif

        }

        public void Run()
        {
            if (_surfaces.Count == 0)
                return;


            CheckMedPic();

            Engine.Instance.SceneTree.Initialize();

            _layerManager.AttachLayers();

            while (_isRunning)
            {
                Engine.Profiler.BeginFrame();

                Engine.Profiler.Cpu.BeginScope("APPLICATION_LOOP");

                float timescale = Engine.Instance.TimeScale;
                float simulationTargetDeltaTime = 1 / Engine.Instance.SimulationTargetFramerate;
                float deltaTime = (float)_frameTimer.GetElapsedSeconds();
                _systemInfoTimer += deltaTime;
                Engine.Instance.FrameCount = _numFrames;

                _mainSurface.Window.PumpEvents();
                if (!_mainSurface.SkipRefresh)
                {
                    Engine.InputSystem.Update(Engine.Instance.SceneTree);
                }

                _deltaTimeAccumulator += Math.Min(deltaTime, 0.25f);
                while (_deltaTimeAccumulator >= simulationTargetDeltaTime)
                {
                    FixedUpdate(simulationTargetDeltaTime * timescale);
                    _deltaTimeAccumulator -= simulationTargetDeltaTime;
                }

                float alpha = _deltaTimeAccumulator / simulationTargetDeltaTime;
                alpha = Math.Clamp(alpha, 0f, 1f);
                Engine.Instance.InterpolationAlpha = alpha;

                Update(deltaTime * timescale);

                if (!_mainSurface.SkipRefresh)
                {
                    ICommandList cmd = Engine.GraphicsDevice.GetCommandList();
                    cmd.Begin();

                    cmd.SetFramebuffer(_mainSurface.Framebuffer);
                    cmd.ClearColor(0, Colors.Black);

                    ImguiRenderer.BeginFrame(_mainSurface, deltaTime);
                    UpdateCursor();
                    Render(cmd, _mainSurface);

                    cmd.End();
                    Engine.GraphicsDevice.Submit(cmd);

                    _mainSurface.Present();
                }

                if (_mainSurface.Window.IsExiting)
                {
                    _mainSurface.Window.Close();
                    _mainSurface.Dispose();
                    _isRunning = false;
                }
                else if (!_mainSurface.Window.IsVisible)
                    _mainSurface.Window.IsVisible = true;

                _numFrames++;

                if (_systemInfoTimer >= 2.0f)
                {
                    _systemInfoTimer = 0.0f;

                    Engine.GraphicsDevice.UpdateMemoryInfo();
                }

                Engine.Profiler.Cpu.EndScope();

                if (_mainSurface.SkipRefresh)
                {
                    Thread.Sleep(16);
                    Console.WriteLine("Window on low prio mode");
                }
            }

            // Application loop terminated.
            _layerManager.DetachLayers();
            Engine.Instance.ProjectSystem.Unload();
            Engine.Renderer.Dispose();
            Engine.GraphicsDevice.Dispose();
        }

        void FixedUpdate(float deltaTime)
        {
            _layerManager.FixedUpdateLayers(deltaTime);
            Engine.Instance.SceneTree.TickFixed(deltaTime);
        }

        void Update(float deltaTime)
        {
            _layerManager.UpdateLayers(deltaTime);
            Engine.Instance.SceneTree.Tick(deltaTime);
        }

        void Render(ICommandList cmd, WindowSurface surface)
        {
            _layerManager.RenderLayers(cmd);

            Engine.Renderer.SetupFrame(Engine.Instance.FrameCount);
            Engine.Instance.ViewportManager.RenderAll(cmd);
            Engine.Renderer.EndFrame();

            _layerManager.PostRenderLayers(cmd);
            ImguiRenderer.EndFrame(cmd, surface);
        }

        public void AddLayer(Layer layer)
        {
            layer.Application = this;
            _layerManager.AddLayer(layer);
        }

        public void RemoveLayer(Layer layer)
        {
            _layerManager.RemoveLayer(layer);
        }

        void UpdateCursor()
        {
            if (Cursor.StateDirty)
            {
                MainWindow.Window!.CursorState = (OpenTK.Windowing.Common.CursorState)Cursor.CursorState;

                Cursor.StateDirty = false;
            }

            if (Cursor.ShapeDirty)
            {
                MainWindow!.Window!.Cursor = WindowUtil.ConvertCursorShape(Cursor.CursorShape);

                Cursor.ShapeDirty = false;
            }

            if (Cursor.PosDirty)
            {
                MainWindow!.Window.MousePosition = new OpenTK.Mathematics.Vector2(Cursor.MousePosition.X, Cursor.MousePosition.Y);
                Cursor.PosDirty = false;
            }
        }

        void CheckMedPic()
        {
            if (File.Exists(Path.Combine(Engine.BasePath, "../", "MED.png")))
            {

            }
            else if (File.Exists(Path.Combine(Engine.BasePath, "../../", "MED.png")))
            {

            }
            else
            {
                throw new FileNotFoundException("Load bearing image not found.");
            }
        }
    }
}
