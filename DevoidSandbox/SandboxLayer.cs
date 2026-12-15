using DevoidEngine.Core;
using DevoidEngine.Logging;
using DevoidEngine.Nodes;
using DevoidEngine.UI;
using DevoidEngine.UI.Text;
using DevoidEngine.UI.ThemeSystem;
using DevoidEngine.Util;
using DevoidGPU;

namespace DevoidSandbox
{
    public class SandboxLayer : Layer
    {
        public override void OnAttach()
        {
            DevoidLog.Debug("Sandbox layer added.");
            DevoidLog.Debug("Creating sandbox scene.");


            Scene scene = Engine.Instance.SceneTree.LoadScene(new Scene(Engine.Instance.SceneTree));

            scene.SetMode(SceneMode.Play);
            scene.CreateNode<Camera3D>();
            UIFlexboxNode node0 = scene.CreateNode<UIFlexboxNode>();
            node0.Align = AlignItems.Start;
            node0.Justify = JustifyContent.Start;
            node0.Direction = FlexDirection.Column;
            node0.RootMode = RootSizeMode.FillViewport;
            node0.Gap = 0;


            {
                SampleRectNode node1 = scene.CreateNode<SampleRectNode>();
                node1.SetParent(node0);
                node1.Layout.FlexGrowCross = 1;
                node1.Align = AlignItems.Start;
                node1.Padding = Padding.GetAll(10);
                node1.PreferredColor = Colors.OliveGreen;

                SampleRectNode node2 = scene.CreateNode<SampleRectNode>();
                node2.SetParent(node1);
                node2.PreferredColor = Colors.YellowishOrange;
                node2.Padding = Padding.GetAll(10);
                node2.Layout.FlexGrowMain = 1;

                UILabelNode label = scene.CreateNode<UILabelNode>();
                label.SetParent(node2);
                label.Text = "Hello World!";
                label.Overflow = TextOverflow.Wrap;
                label.Layout.FlexGrowMain = 1;
                label.HorizontalAlignment = TextHorizontalAlignment.Center;
                label.VerticalAlignment = TextVerticalAlignment.Center;
                label.AddFontSizeOverride(StyleKeys.FontSize, 128);
                label.AddFontOverride(StyleKeys.Font, FontHelper.LoadFont(Engine.GetEngineBaseResolvedPath("Content/Fonts/Jacquard12-Regular.ttf"), new()));
                label.ClipContents = true;
            }

            {
                SampleRectNode node1 = scene.CreateNode<SampleRectNode>();
                node1.SetParent(node0);
                node1.Layout.FlexGrowCross = 1;
                node1.Layout.FlexGrowMain = 1;
                node1.Padding = Padding.GetAll(10);
                node1.PreferredColor = Colors.OliveGreen;

                SampleRectNode node2 = scene.CreateNode<SampleRectNode>();
                node2.SetParent(node1);
                node2.PreferredColor = Colors.YellowishOrange;
                node2.Align = AlignItems.Stretch;
                node2.Layout.FlexGrowMain = 1;
                node2.Padding = Padding.GetAll(10);
                node2.PreferredSize = new(50, 50);

                UIScrollContainer scrollContainer = scene.CreateNode<UIScrollContainer>();
                scrollContainer.SetParent(node2);
                scrollContainer.Layout.FlexGrowCross = 1;
                scrollContainer.Layout.FlexGrowMain = 1;

                UILabelNode label = scene.CreateNode<UILabelNode>();
                label.SetParent(scrollContainer);
                label.AddFontSizeOverride(StyleKeys.FontSize, 16);
                label.AddFontOverride(StyleKeys.Font, FontHelper.LoadFont(Engine.GetEngineBaseResolvedPath("Content/Fonts/Inter.ttf"), new()));
                label.Text = "Lorem ipsum dolor sit amet, consectetur adipiscing elit. Sed vulputate nulla est, non convallis ipsum fringilla fringilla. Nullam porta lorem imperdiet justo ornare tempus. Mauris efficitur vel mauris non dapibus. Etiam quam massa, molestie non mauris eu, ornare vestibulum neque. Donec sodales in lacus ac vehicula. Sed semper odio in nisl suscipit facilisis. Lorem ipsum dolor sit amet, consectetur adipiscing elit. Vestibulum bibendum urna nec elit varius malesuada. In vel dignissim neque, et convallis libero. Integer eget est dolor. Praesent in dapibus est. Aenean aliquam egestas suscipit. Nullam eget arcu tempus, ornare massa ut, venenatis mi. Suspendisse congue nunc nec mauris dapibus, vel varius elit efficitur.\r\n\r\nMauris eu congue elit. Maecenas mollis elementum magna, dapibus fermentum lacus dapibus eu. Vivamus nec ante sed orci scelerisque vestibulum ac ac ligula. Nulla vitae ante suscipit, iaculis eros sit amet, cursus lorem. Curabitur in sapien diam. Curabitur commodo auctor tincidunt. Ut lacinia non eros vel finibus. Maecenas vel dapibus lectus, non maximus nibh. Nam pharetra, sem eu maximus dictum, justo ante feugiat mi, eu malesuada dui leo ac purus.\r\n\r\nNunc rutrum, lorem at malesuada tincidunt, arcu enim varius nibh, quis egestas eros felis non augue. Quisque scelerisque suscipit augue sodales imperdiet. Sed libero massa, tempus nec fermentum ultricies, malesuada eget quam. In finibus, mauris eu scelerisque iaculis, dolor turpis laoreet enim, ac faucibus nisl dui a dui. Aenean sagittis felis erat, in tincidunt purus aliquam at. Donec luctus, velit non facilisis rhoncus, nulla tortor auctor diam, in varius enim neque at diam. Sed eget porttitor urna. Duis semper sit amet felis malesuada facilisis.\r\n\r\nDonec eu ex interdum, interdum purus non, posuere risus. Mauris vel mauris a arcu porta egestas ultrices sit amet arcu. Ut convallis et urna sit amet porta. Interdum et malesuada fames ac ante ipsum primis in faucibus. Cras ut leo ut neque placerat varius. Integer non nisl suscipit, congue augue et, fringilla mi. Aenean tempus, lacus venenatis pharetra dignissim, elit elit iaculis est, id porta tellus ante nec velit. Aliquam vel tellus ut ante imperdiet pulvinar interdum pharetra ante. Aliquam vel pulvinar elit, sit amet suscipit sapien.\r\n\r\nProin massa metus, rhoncus vel auctor ut, dictum sed enim. Etiam efficitur nulla lorem, in maximus massa blandit ac. Praesent eget diam vitae lectus tincidunt suscipit sit amet et nisi. Curabitur a erat eget est porttitor euismod ut quis odio. Integer quis elit ipsum. Integer at vehicula dolor. Interdum et malesuada fames ac ante ipsum primis in faucibus. Duis scelerisque, nisl iaculis ornare vestibulum, neque purus convallis est, at ultricies metus arcu ac erat. Donec tempor massa fringilla diam ornare finibus. Nam imperdiet eu nisi nec dapibus. Donec elementum sem elit, vel cursus leo sagittis nec. Cras diam enim, auctor vitae turpis tristique, venenatis laoreet leo. ";
                label.Overflow = TextOverflow.Wrap;
                label.HorizontalAlignment = TextHorizontalAlignment.Left;
                label.Layout.FlexGrowMain = 1;
                label.ClipContents = true;
            }

            {
                SampleRectNode node1 = scene.CreateNode<SampleRectNode>();
                node1.SetParent(node0);
                node1.Layout.FlexGrowCross = 1;
                node1.Align = AlignItems.End;
                node1.Padding = Padding.GetAll(10);
                node1.PreferredColor = Colors.OliveGreen;

                SampleRectNode node2 = scene.CreateNode<SampleRectNode>();
                node2.SetParent(node1);
                node2.PreferredColor = Colors.YellowishOrange;
                node2.Layout.FlexGrowMain = 1;
                node2.Padding = Padding.GetAll(10);
                node2.PreferredSize = new(50, 50);

                UILabelNode label = scene.CreateNode<UILabelNode>();
                label.SetParent(node2);
                label.AddFontSizeOverride(StyleKeys.FontSize, 16);
                label.AddFontOverride(StyleKeys.Font, FontHelper.LoadFont(Engine.GetEngineBaseResolvedPath("Content/Fonts/Inter.ttf"), new()));
                label.Text = "The footer.";
                label.VerticalAlignment = TextVerticalAlignment.Center;
                label.Overflow = TextOverflow.Wrap;
                label.Layout.FlexGrowMain = 1;
            }

            //{
            //    SampleRectNode node1 = scene.CreateNode<SampleRectNode>();
            //    node1.SetParent(node0);
            //    node1.Direction = FlexDirection.Column;
            //    node1.Layout.FlexGrowCross = 1;
            //    node1.Layout.FlexGrowMain = 1;
            //    node1.Align = AlignItems.Start;
            //    node1.Padding = Padding.GetAll(10);
            //    node1.PreferredColor = Colors.OliveGreen;

            //    SampleRectNode node2 = scene.CreateNode<SampleRectNode>();
            //    node2.SetParent(node1);
            //    node2.PreferredColor = Colors.SandyBrown;
            //    node2.Layout.FlexGrowMain = 1;
            //    node2.PreferredSize = new(50, 50);
            //}

            //{
            //    SampleRectNode node1 = scene.CreateNode<SampleRectNode>();
            //    node1.SetParent(node0);
            //    node1.Direction = FlexDirection.Column;
            //    node1.Layout.FlexGrowCross = 1;
            //    node1.Layout.FlexGrowMain = 1;
            //    node1.Align = AlignItems.Center;
            //    node1.Padding = Padding.GetAll(10);
            //    node1.PreferredColor = Colors.OliveGreen;

            //    SampleRectNode node2 = scene.CreateNode<SampleRectNode>();
            //    node2.SetParent(node1);
            //    node2.PreferredColor = Colors.SandyBrown;
            //    node2.Layout.FlexGrowMain = 1;
            //    node2.PreferredSize = new(50, 50);
            //}

            //{
            //    SampleRectNode node1 = scene.CreateNode<SampleRectNode>();
            //    node1.SetParent(node0);
            //    node1.Direction = FlexDirection.Column;
            //    node1.Layout.FlexGrowCross = 1;
            //    node1.Layout.FlexGrowMain = 1;
            //    node1.Align = AlignItems.End;
            //    node1.Padding = Padding.GetAll(10);
            //    node1.PreferredColor = Colors.OliveGreen;

            //    SampleRectNode node2 = scene.CreateNode<SampleRectNode>();
            //    node2.SetParent(node1);
            //    node2.PreferredColor = Colors.SandyBrown;
            //    node2.Layout.FlexGrowMain = 1;
            //    node2.PreferredSize = new(50, 50);
            //}

            Application.MainWindow.OnResize += OnMainWindowResize;
            Engine.Instance.SceneTree.RootViewport.Resize(Application.MainWindow.Window.ClientSize.X, Application.MainWindow.Window.ClientSize.Y);
        }

        public override void OnDetach()
        {

        }

        public void OnMainWindowResize(int width, int height)
        {
            Engine.Instance.SceneTree.RootViewport.Resize(width, height);
        }

        public override void OnPostRender(ICommandList cmd)
        {
            cmd.SetFramebuffer(Application.MainWindow.Framebuffer);
            cmd.ClearColor(0, Colors.White);
            Engine.Renderer.PushViewport(cmd, new()
            {
                X = 0, Y = 0, Width = Application.MainWindow.Window.ClientSize.X, Height = Application.MainWindow.Window.ClientSize.Y
            });
            Engine.Renderer.API.RenderToScreen(cmd, Engine.Instance.SceneTree.RootViewport.OutputTexture!);
            Engine.Renderer.PopViewport(cmd);
        }
    }
}
