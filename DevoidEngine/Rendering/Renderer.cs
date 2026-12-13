using DevoidEngine.Core;
using DevoidEngine.Logging;
using DevoidEngine.Rendering.RGraph;
using DevoidEngine.Rendering.RGraph.TestPasses;
using DevoidGPU;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace DevoidEngine.Rendering
{
    public struct ViewportRect
    {
        public int X;
        public int Y;
        public int Width;
        public int Height;
    }
    public struct ScissorRect
    {
        public int X;
        public int Y;
        public int Width;
        public int Height;
    }

    public enum RenderTechnique
    {
        Forward
    }

    public struct RendererConfig
    {
        public RenderTechnique Technique;
    }

    public class Renderer
    {
        public const uint MAX_SPOT_LIGHTS = 32;
        public const uint MAX_POINT_LIGHTS = 32;
        public const uint MAX_DIRECTIONAL_LIGHTS = 1;

        public RenderTechnique Technique;
        public IRenderTechnique RenderTechniqueImpl = null!;

        public RenderAPI API = null!;
        public CanvasRenderer CanvasRenderer = null!;

        public IDescriptorSet PerCameraDescriptor = null!;
        public IDescriptorSet PerObjectDescriptor = null!;

        public UniformBuffer CameraInfoBuffer = null!;
        public UniformBuffer ObjectInfoBuffer = null!;

        private readonly Stack<ViewportRect> _viewportStack = [];
        private readonly Stack<ScissorRect> _scissorStack = [];
        private ViewportRect _currentViewport;
        private ScissorRect _currentScissor;


        private readonly Dictionary<Viewport, RenderGraph> ViewportGraphs = [];

        public void Initialize(RendererConfig config)
        {
            Technique = config.Technique;
            API = new();
            CanvasRenderer = new();

            IDescriptorLayout PerCameraDescriptorLayout = Engine.GraphicsDevice.CreateDescriptorLayout(
                [
                    new() {
                        Binding = 0,
                        Stages = ShaderStage.Vertex | ShaderStage.Fragment,
                        Type = DescriptorType.UniformBuffer
                    }
                ]
            );

            IDescriptorLayout PerObjectDescriptorLayout = Engine.GraphicsDevice.CreateDescriptorLayout(
                [
                    new() {
                        Binding = 1,
                        Stages = ShaderStage.Vertex | ShaderStage.Fragment,
                        Type = DescriptorType.UniformBuffer
                    }
                ]
            );

            PerCameraDescriptor = Engine.GraphicsDevice.CreateDescriptorSet(PerCameraDescriptorLayout);
            PerObjectDescriptor = Engine.GraphicsDevice.CreateDescriptorSet(PerObjectDescriptorLayout);

            CameraInfoBuffer = UniformBuffer.Create(ResourceUsage.Dynamic, (uint)Unsafe.SizeOf<CameraData>());
            ObjectInfoBuffer = UniformBuffer.Create(ResourceUsage.Dynamic, (uint)Unsafe.SizeOf<MeshRenderData>());


            PerCameraDescriptor.SetUniformBuffer(0, CameraInfoBuffer.GPU);
            PerObjectDescriptor.SetUniformBuffer(1, ObjectInfoBuffer.GPU);
        }

        public void SetupTestGraphPasses(RenderGraph graph)
        {
            graph.AddPass(new TestDebugPreviewPass());
            graph.AddPass(new TestShadowMapPass());
            graph.AddPass(new TestGbufferPass());
            graph.AddPass(new TestLightingPass());
            graph.AddPass(new TestBloomPass());
            graph.AddPass(new TestCompositePass());

            graph.RegisterPersistentResource("Backbuffer", Texture.Default);
        }

        public void SetupGraphPasses(RenderGraph graph, Viewport viewport)
        {
            graph.AddPass(new UIRenderPass());
            graph.RegisterPersistentResource("FinalOutput", viewport.OutputTexture!);
        }

        public void SetupFrame(uint frameCount)
        {
            //Console.WriteLine("Setting up frame");
        }

        public void EndFrame()
        {
            //Console.WriteLine("Frame over");
        }

        public void RenderViewport(ICommandList cmd, Viewport viewport)
        {
            PushViewport(cmd, new()
            {
                X = 0, Y = 0,
                Width = viewport.Width, Height = viewport.Height
            });

            cmd.SetDescriptorSet(0, PerCameraDescriptor);
            cmd.SetDescriptorSet(1, PerObjectDescriptor);

            RenderGraph graph = ViewportGraphs[viewport];
            graph.Execute(cmd, viewport);

            PopViewport(cmd);
        }

        public void RegisterViewport(Viewport viewport)
        {
            if (ViewportGraphs.ContainsKey(viewport))
            {
                throw new InvalidOperationException("Cannot register viewport again.");
            }

            RenderGraph graph = new(new RenderResourceCache(Engine.GraphicsDevice));
            DevoidLog.Info(LogCategory.Rendering, $"New rendergraph created for viewport ID: {viewport.Id}");

            SetupGraphPasses(graph, viewport);

            graph.Compile(new()
            {
                Viewport = viewport
            });

            ViewportGraphs.Add(viewport, graph);
        }

        public void ResizeViewport(Viewport viewport)
        {
            if (!ViewportGraphs.TryGetValue(viewport, out var cache))
                throw new InvalidOperationException("Viewport was not registered.");
            cache.Dispose();
            DevoidLog.Info(LogCategory.Rendering, $"Viewport ID: {viewport.Id} was resized, rebuilding rendergraph.");
            RenderGraph graph = new(new RenderResourceCache(Engine.GraphicsDevice));
            DevoidLog.Info(LogCategory.Rendering, $"New rendergraph created for viewport ID: {viewport.Id}");

            SetupGraphPasses(graph, viewport);

            graph.Compile(new()
            {
                Viewport = viewport
            });
            ViewportGraphs[viewport] = graph;
        }

        public void RemoveViewport(Viewport viewport)
        {
            if (ViewportGraphs.TryGetValue(viewport, out RenderGraph? cache))
            {
                cache.Dispose();
                ViewportGraphs.Remove(viewport);
                DevoidLog.Info(LogCategory.Rendering, $"Viewport ID: {viewport.Id} and its rendergraph disposed.");
                return;
            }

            throw new InvalidOperationException("Viewport was not registered, cannot be removed.");
        }

        public void Dispose()
        {
            foreach (var kvp in ViewportGraphs)
                kvp.Value.Dispose();

            ViewportGraphs.Clear();
        }

        public void UpdateCameraBuffer(CameraData data)
        {
            CameraInfoBuffer.Update(data);
        }

        public void UpdatePerObjectData(Matrix4x4 model, float uniqueIdentifier = -1)
        {
            Matrix4x4.Invert(model, out var ModelMatrixInv);

            MeshRenderData meshRenderData = new()
            {
                ModelMatrix = model,
                ModelMatrixInv = ModelMatrixInv,
                UniqueIdentifier = uniqueIdentifier
            };


            ObjectInfoBuffer.Update(meshRenderData);
        }

        #region RASTERIZERSTATE
        public void PushViewport(ICommandList cmd, ViewportRect viewport)
        {
            _viewportStack.Push(_currentViewport);
            _currentViewport = viewport;
            cmd.SetViewport(viewport.X, viewport.Y, viewport.Width, viewport.Height);
        }
        public void PopViewport(ICommandList cmd, bool setPrevious = true)
        {
            if (_viewportStack.Count == 0)
                return;
            _currentViewport = _viewportStack.Pop();
            if (setPrevious)
                cmd.SetViewport(_currentViewport.X, _currentViewport.Y, _currentViewport.Width, _currentViewport.Height);
        }
        public void PushScissor(ICommandList cmd, ScissorRect scissor)
        {
            _scissorStack.Push(_currentScissor);
            _currentScissor = scissor;
            cmd.SetScissor(scissor.X, scissor.Y, scissor.Width, scissor.Height);
        }
        public void PopScissor(ICommandList cmd, bool setPrevious = true)
        {
            if (_scissorStack.Count == 0)
                return;
            _currentScissor = _scissorStack.Pop();
            if (setPrevious)
                cmd.SetScissor(_currentScissor.X, _currentScissor.Y, _currentScissor.Width, _currentScissor.Height);
        }
        #endregion
    }
}
