using DevoidEngine.Core;
using DevoidEngine.UI;
using DevoidEngine.Util;
using DevoidGPU;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace DevoidEngine.Rendering
{
    public class CanvasRenderer
    {
        [StructLayout(LayoutKind.Sequential)]
        struct UIMaterialData
        {
            public Vector4 Color;
            public Vector4 BorderColor;
            public Vector4 CornerRadius;
            public Vector2 RectSize;
            public float BorderWidth;
            public int SDFPixelRange;
            public int MaterialType;
            public int UsesTexture;
        }

        public RIDOwner<UICanvasItemEntry> canvasEntries;
        private readonly List<UICanvasItemEntry> orderedEntries;
        private readonly Ref<Mesh> QuadMesh;
        private readonly Shader UIShader;
        private readonly IPipeline UIPipeline;
        private readonly UniformBuffer UIMaterialBuffer;
        private readonly IDescriptorSet UIDescriptorSet;
        private readonly Sampler UISampler;

        private bool wasScissorSet = false;
        private bool isDirty = true;
        public CanvasRenderer()
        {
            canvasEntries = new();
            orderedEntries = [];
            QuadMesh = new Ref<Mesh>(PrimitiveMeshes.GetQuad()); // this is stupid and defeats the whole purpose of having a ref class. borrow or register with a resource manager.

            UIShader = new("UI Shader", Engine.GetEngineBaseResolvedPath("Content/Shaders/ui.vert.hlsl"), Engine.GetEngineBaseResolvedPath("Content/Shaders/ui.frag.hlsl"));

            UIPipeline = Engine.GraphicsDevice.CreateGraphicsPipeline(new()
            {
                VertexShader = UIShader.GetActivePass().VS,
                PixelShader = UIShader.GetActivePass().FS,
                DepthStencil = new()
                {
                    DepthFunc = CompareFunc.Never,
                    DepthTest = false,
                    DepthWrite = false
                },
                VertexLayout = Vertex.VertexInfo,
                Rasterizer = new()
                {
                    CullMode = CullMode.Back,
                    EnableScissor = true,
                    FillMode = FillMode.Solid
                },
                Topology = PrimitiveType.Triangles,
                Blend = PipelineHelper.ParseBlend(BlendMode.AlphaBlend)
            });

            IDescriptorLayout UIDescriptorLayout = Engine.GraphicsDevice.CreateDescriptorLayout(
                [
                    new() {
                        Binding = 5,
                        Stages = ShaderStage.Vertex | ShaderStage.Fragment,
                        Type = DescriptorType.UniformBuffer
                    },
                    new() {
                        Binding = 0,
                        Stages = ShaderStage.Fragment,
                        Type = DescriptorType.Texture
                    },
                    new() {
                        Binding = 0,
                        Stages = ShaderStage.Fragment,
                        Type = DescriptorType.Sampler
                    }
                ]
            );

            UIDescriptorSet = Engine.GraphicsDevice.CreateDescriptorSet(UIDescriptorLayout);

            UIMaterialBuffer = UniformBuffer.Create(ResourceUsage.Dynamic, (uint)Unsafe.SizeOf<UIMaterialData>());
            UIMaterialBuffer.Update(new UIMaterialData()
            {
                Color = Colors.YellowishOrange,
                RectSize = new Vector2(10),
                UsesTexture = 0
            });


            UISampler = Sampler.Default;

            UIDescriptorSet.SetUniformBuffer(5, UIMaterialBuffer.GPU);
            UIDescriptorSet.SetSampler(0, UISampler.GPU);
        }

        public RID RegisterCanvasItem(CanvasItem item)
        {
            UICanvasItemEntry entry = new()
            {
                Item = item
            };

            int low = 0;
            int high = orderedEntries.Count;

            while (low < high)
            {
                int mid = low + (high - low) / 2;

                if (orderedEntries[mid].ZIndex <= entry.ZIndex)
                    low = mid + 1;
                else
                    high = mid;
            }

            orderedEntries.Insert(low, entry);

            return canvasEntries.MakeRID(entry);
        }

        public void UnregisterCanvasItem(RID id)
        {
            UICanvasItemEntry entry = canvasEntries.Get(id);

            orderedEntries.Remove(entry);
            entry.Parent = null;
            entry.Commands.Clear();
            canvasEntries.Free(id);
            isDirty = true;
        }

        private void SortOrderedEntries(UICanvasItemEntry entry)
        {
            int low = 0;
            int high = orderedEntries.Count;

            while (low < high)
            {
                int mid = low + (high - low) / 2;

                if (orderedEntries[mid].ZIndex <= entry.ZIndex)
                    low = mid + 1;
                else
                    high = mid;
            }

            orderedEntries.Insert(low, entry);
        }
        public void MarkDirty()
        {
            isDirty = true;
        }
        public void UpdateTransform(RID id, Matrix4x4 transform)
        {
            UICanvasItemEntry entry = canvasEntries.Get(id);
            entry.Transform = transform;
        }
        public void SetParentCanvasItem(RID id, CanvasItem? parent)
        {
            UICanvasItemEntry entry = canvasEntries.Get(id);
            entry.Parent = parent;
        }
        public void SetVisibility(RID id, bool visible)
        {
            UICanvasItemEntry entry = canvasEntries.Get(id);
            entry.Visibility = visible;
        }
        public void RenderViewport(ICommandList cmd, Viewport viewport)
        {
            viewport.World2D.UpdateLayout(new(viewport.Width, viewport.Height));

            if (!isDirty)
                return;

            cmd.ClearColor(0, Colors.Transparent);
            cmd.SetDescriptorSet(2, UIDescriptorSet);
            cmd.SetScissor(0, 0, viewport.Width, viewport.Height);
            UpdateCanvasItems(cmd, viewport);

            isDirty = false;
        }

        public void UpdateCanvasItems(ICommandList cmd, Viewport viewport)
        {

            for (int i = 0; i < orderedEntries.Count; i++)
            {
                UICanvasItemEntry entry = orderedEntries[i];

                if (entry.CommandsDirty)
                {
                    entry.Commands.Clear();
                    entry.Item.Draw();
                    entry.CommandsDirty = false;
                }

                if (!entry.Item.Visible)
                    continue;

                if (entry.Item.ClipRect.HasValue)
                {
                    Rect clip = entry.Item.ClipRect.Value;
                    cmd.SetScissor((int)clip.Position.X, (int)clip.Position.Y, (int)(clip.Position.X + clip.Size.X), (int)(clip.Position.Y + clip.Size.Y));
                    wasScissorSet = true;
                }
                else if (wasScissorSet)
                {
                    cmd.SetScissor(0, 0, viewport.Width, viewport.Height);
                    wasScissorSet = false;
                }

                DrawCommands(cmd, entry);
            }
        }

        void DrawCommands(ICommandList cmd, UICanvasItemEntry entry)
        {
            cmd.SetPipeline(UIPipeline);

            List<IUIDrawCommand> commands = entry.Commands;

            for (int j = 0; j < commands.Count; j++)
            {

                switch (commands[j])
                {
                    case DrawSolidRectCommand dCommand:
                        {
                            Matrix4x4 model = Matrix4x4.CreateScale(new Vector3(dCommand.Rect.Size, 1)) * Matrix4x4.CreateTranslation(new Vector3(dCommand.Rect.Position, 1));
                            model *= entry.Transform;
                            Engine.Renderer.UpdatePerObjectData(model);

                            UIMaterialData matData = new()
                            {
                                Color = dCommand.Color,
                                RectSize = dCommand.Rect.Size,
                                BorderColor = dCommand.BorderColor,
                                BorderWidth = dCommand.BorderWidth,
                                CornerRadius = dCommand.CornerRadius,
                                MaterialType = 0,
                                UsesTexture = 0
                            };

                            UIMaterialBuffer.Update(matData);
                            QuadMesh.Value.Draw(cmd);
                            break;
                        }

                    case DrawTexturedRectCommand dCommand:
                        {
                            Matrix4x4 model = Matrix4x4.CreateScale(new Vector3(dCommand.Rect.Size, 1)) * Matrix4x4.CreateTranslation(new Vector3(dCommand.Rect.Position, 1));
                            model *= entry.Transform;
                            Engine.Renderer.UpdatePerObjectData(model);

                            UIMaterialData matData = new()
                            {
                                Color = dCommand.Modulate,
                                RectSize = dCommand.Rect.Size,
                                MaterialType = 0,
                                UsesTexture = 1
                            };

                            UIDescriptorSet.SetTexture(0, dCommand.Texture.GPU);
                            cmd.SetDescriptorSet(2, UIDescriptorSet);
                            UIMaterialBuffer.Update(matData);
                            QuadMesh.Value.Draw(cmd);
                            break;
                        }

                    case DrawTextCommand dCommand:
                        {
                            Matrix4x4 model = Matrix4x4.CreateTranslation(new Vector3(dCommand.Rect.Position, 1));
                            model *= entry.Transform;
                            Engine.Renderer.UpdatePerObjectData(model);

                            UIMaterialData matData = new()
                            {
                                Color = dCommand.Color,
                                RectSize = dCommand.Rect.Size,
                                SDFPixelRange = dCommand.SDFPixelRange,
                                MaterialType = 1,
                                UsesTexture = 1
                            };

                            UIMaterialBuffer.Update(matData);

                            UIDescriptorSet.SetTexture(0, dCommand.FontAtlas.GPU);
                            cmd.SetDescriptorSet(2, UIDescriptorSet);

                            // Bind dCommand.FontAtlas here using your texture descriptor API.
                            dCommand.TextMesh.Draw(cmd);
                            break;
                        }
                }
            }
        }

        public void MarkItemDirty(RID id)
        {
            UICanvasItemEntry entry = canvasEntries.Get(id);
            entry.Commands.Clear();
            entry.CommandsDirty = true;
            isDirty = true;
        }

        public void AddDrawCommand(RID id, IUIDrawCommand command)
        {
            UICanvasItemEntry entry = canvasEntries.Get(id);
            entry.Commands.Add(command);
        }
    }
}
