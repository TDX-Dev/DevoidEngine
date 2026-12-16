using DevoidEngine.Core;
using DevoidEngine.Rendering.RGraph;
using DevoidEngine.Util;
using DevoidGPU;
using System.Numerics;

namespace DevoidEngine.Rendering
{
    public class UIRenderPass : RenderPass
    {
        RID UIRenderTexture;
        RenderTarget UIRenderTarget = null!;

        public UIRenderPass()
        {
            Name = "UIRenderPass";
        }

        public override void Setup(RenderGraphContext ctx, RenderGraphBuilder builder)
        {
            UIRenderTexture = builder.CreateTexture("UIRenderOutput", new()
            {
                Height = ctx.Viewport.Height,
                Width = ctx.Viewport.Width,
                Depth = 1,
                Name = "UIRenderOutput",
                ArraySize = 1,
                CpuAccess = CPUAccess.None,
                Dimension = TextureDimension.Texture2D,
                Format = TextureFormat.RGBA8UNorm,
                MipLevels = 1,
                Usage = TextureUsage.RenderTarget | TextureUsage.ShaderResource,
                Samples = new(1, 0),
                ResourceUsage = ResourceUsage.Default
            });


            builder.AddTextureDependency(UIRenderTexture, RGResourceAccessType.Write);

            builder.AddTextureDependency(builder.FindTexture("FinalOutput")!.Value, RGResourceAccessType.Write);

            UIRenderTarget = RenderTarget.Create(1);
        }

        public override void Execute(RenderGraphExecutionContext context)
        {
            UIRenderTarget.SetColorAttachment(0, context.GetTexture(UIRenderTexture));

            Matrix4x4 orthographic = Matrix4x4.CreateOrthographicOffCenter
            (
                0, context.Viewport.Width,
                context.Viewport.Height, 0,
                -1f, 1f
            );

            CameraData ScreenData = new()
            {
                View = Matrix4x4.Identity,
                Projection = orthographic,
                CameraPosition = Vector3.Zero,
                NearClip = -1f,
                FarClip = 1f,
                ScreenSize = new Vector2(context.Viewport.Width, context.Viewport.Height)
            };

            Engine.Renderer.UpdateCameraBuffer(ScreenData);

            //Console.WriteLine("Executing");
            context.CommandList.SetFramebuffer(UIRenderTarget.GPU);
            //context.CommandList.ClearColor(0, Colors.Transparent);
            Engine.Renderer.PushViewport(context.CommandList, new()
            {
                X = 0, Y = 0,
                Width = context.Viewport.Width,
                Height = context.Viewport.Height
            });
            Engine.Renderer.CanvasRenderer.RenderViewport(context.CommandList, context.Viewport);
            Engine.Renderer.PopViewport(context.CommandList);


            UIRenderTarget.SetColorAttachment(0, context.Viewport.OutputTexture!);
            context.CommandList.SetFramebuffer(UIRenderTarget.GPU);
            context.CommandList.ClearColor(0, Colors.White);
            Engine.Renderer.API.RenderToScreen(context.CommandList, context.GetTexture(UIRenderTexture));
        }

    }
}
