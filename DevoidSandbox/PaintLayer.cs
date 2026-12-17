using DevoidEngine.Core;
using DevoidEngine.Logging;
using DevoidEngine.Nodes;
using DevoidEngine.UI;
using DevoidEngine.UI.Text;
using DevoidEngine.UI.ThemeSystem;
using DevoidEngine.UI.ThemeSystem.Styleboxes;
using DevoidEngine.Util;
using DevoidGPU;
using DevoidSandbox.ModConfigManager;
using NativeFileDialogSharp;
using System.Numerics;

namespace DevoidSandbox
{
    public class PaintLayer : Layer
    {
        private Scene scene = null!;

        // Main UI
        private UIFlexboxNode rootFlexNode = null!;
        private UIColorRectNode backgroundColorRect = null!;

        // Sidebar
        private UIFlexboxNode sidebarContainer = null!;
        private UIColorRectNode brandingBackground = null!;
        private UILabelNode brandingText = null!;
        private UIColorRectNode modsListTabBackground = null!;
        private UIScrollContainer modsListTabScrollContainer = null!;
        private UIFlexboxNode scrollFlexContentArea = null!;
        private UIColorRectNode folderSelectBackground = null!;
        private UIButtonNode folderSelectButton = null!;

        // Config panel
        private UIFlexboxNode configFlexContainer = null!;
        private UIFlexboxNode configHeaderFlexContainer = null!;
        private UIButtonNode configHeaderClientButton = null!;
        private UIButtonNode configHeaderServerButton = null!;
        private UIButtonNode configHeaderCommonButton = null!;
        private UIColorRectNode configHeaderOtherArea = null!;
        private UIColorRectNode configListBackground = null!;
        private UIScrollContainer configListScrollArea = null!;
        private UIFlexboxNode configListScrollContent = null!;
        private UIColorRectNode configListFooterBackground = null!;
        private UILabelNode uiFooterFolderSelectedLabel = null!;
        private UILabelNode uiFooterFolderPathLabel = null!;


        private string currentSelectedPath = string.Empty;

        public override void OnAttach()
        {
            DevoidLog.Debug("Sandbox layer added.");
            DevoidLog.Debug("Creating sandbox scene.");

            scene = Engine.Instance.SceneTree.LoadScene(new Scene(Engine.Instance.SceneTree));

            scene.SetMode(SceneMode.Play);
            scene.CreateNode<Camera3D>();

            CreateUI();

            Application.MainWindow.OnResize += OnMainWindowResize;
            Engine.Instance.SceneTree.RootViewport.Resize(
                Application.MainWindow.Window.ClientSize.X,
                Application.MainWindow.Window.ClientSize.Y
            );
        }

        private void CreateUI()
        {
            rootFlexNode = scene.CreateNode<UIFlexboxNode>();
            rootFlexNode.Align = AlignItems.Start;
            rootFlexNode.Justify = JustifyContent.Start;
            rootFlexNode.Direction = FlexDirection.Column;
            rootFlexNode.RootMode = RootSizeMode.FillViewport;

            // Main background
            backgroundColorRect = scene.CreateNode<UIColorRectNode>();
            backgroundColorRect.SetParent(rootFlexNode);
            backgroundColorRect.Layout.FlexGrowCross = 1;
            backgroundColorRect.Layout.FlexGrowMain = 1;
            backgroundColorRect.Gap = 10;
            backgroundColorRect.Padding = Padding.GetAll(10);

            // Sidebar
            sidebarContainer = scene.CreateNode<UIFlexboxNode>();
            sidebarContainer.SetParent(backgroundColorRect);
            sidebarContainer.Layout.FlexGrowMain = 0.5f;
            sidebarContainer.Gap = 10;
            sidebarContainer.Direction = FlexDirection.Column;
            sidebarContainer.MaxSize = new(360, float.PositiveInfinity);
            sidebarContainer.MinSize = new(300, 0);

            // Branding
            brandingBackground = scene.CreateNode<UIColorRectNode>();
            brandingBackground.SetParent(sidebarContainer);
            brandingBackground.AddColorOverride(StyleKeys.Background, Colors.BlueprintLightBlue);
            brandingBackground.MaxSize = new(float.PositiveInfinity, 100);
            brandingBackground.Layout.FlexGrowMain = 1;

            brandingText = scene.CreateNode<UILabelNode>();
            brandingText.SetParent(brandingBackground);
            brandingText.AddFontOverride(
                StyleKeys.Font,
                FontHelper.LoadFont(Engine.GetEngineBaseResolvedPath("Content/Fonts/DMSansBold.ttf"), new())
            );
            brandingText.Layout.FlexGrowMain = 1;
            brandingText.Layout.FlexGrowCross = 1;
            brandingText.HorizontalAlignment = TextHorizontalAlignment.Center;
            brandingText.VerticalAlignment = TextVerticalAlignment.Center;
            brandingText.Text = "Mods Config Manager";

            // Mods list
            modsListTabBackground = scene.CreateNode<UIColorRectNode>();
            modsListTabBackground.SetParent(sidebarContainer);
            modsListTabBackground.AddColorOverride(StyleKeys.Background, Colors.BlueprintLightBlue);
            modsListTabBackground.Layout.FlexGrowCross = 1;
            modsListTabBackground.Layout.FlexGrowMain = 1;

            modsListTabScrollContainer = scene.CreateNode<UIScrollContainer>();
            modsListTabScrollContainer.SetParent(modsListTabBackground);
            modsListTabScrollContainer.Layout.FlexGrowCross = 1;
            modsListTabScrollContainer.Layout.FlexGrowMain = 1;

            // Folder selection
            folderSelectBackground = scene.CreateNode<UIColorRectNode>();
            folderSelectBackground.SetParent(sidebarContainer);
            folderSelectBackground.AddColorOverride(StyleKeys.Background, Colors.BlueprintLightBlue);
            folderSelectBackground.MaxSize = new(float.PositiveInfinity, 70);
            folderSelectBackground.Layout.FlexGrowMain = 1;
            folderSelectBackground.Padding = Padding.GetAll(10);

            folderSelectButton = scene.CreateNode<UIButtonNode>();
            folderSelectButton.SetParent(folderSelectBackground);
            folderSelectButton.Layout.FlexGrowCross = 1;
            folderSelectButton.Layout.FlexGrowMain = 1;
            folderSelectButton.Text = "Select Folder";

            // Config panel
            configFlexContainer = scene.CreateNode<UIFlexboxNode>();
            configFlexContainer.SetParent(backgroundColorRect);
            configFlexContainer.Gap = 10;
            configFlexContainer.Direction = FlexDirection.Column;
            configFlexContainer.Layout.FlexGrowCross = 1;
            configFlexContainer.Layout.FlexGrowMain = 1;

            configHeaderFlexContainer = scene.CreateNode<UIFlexboxNode>();
            configHeaderFlexContainer.SetParent(configFlexContainer);
            configHeaderFlexContainer.Gap = 10;
            configHeaderFlexContainer.Direction = FlexDirection.Row;
            configHeaderFlexContainer.MaxSize = new(float.PositiveInfinity, 50);
            configHeaderFlexContainer.Layout.FlexGrowCross = 1;
            configHeaderFlexContainer.Layout.FlexGrowMain = 1;

            configHeaderClientButton = scene.CreateNode<UIButtonNode>();
            configHeaderClientButton.Padding = Padding.GetAll(10);
            configHeaderClientButton.SetParent(configHeaderFlexContainer);
            configHeaderClientButton.Text = "Client";
            configHeaderClientButton.Label.AddFontSizeOverride(StyleKeys.FontSize, 16);
            configHeaderClientButton.Disabled = true;

            configHeaderServerButton = scene.CreateNode<UIButtonNode>();
            configHeaderServerButton.Padding = Padding.GetAll(10);
            configHeaderServerButton.SetParent(configHeaderFlexContainer);
            configHeaderServerButton.Text = "Server";
            configHeaderServerButton.Label.AddFontSizeOverride(StyleKeys.FontSize, 16);
            configHeaderServerButton.Disabled = true;

            configHeaderCommonButton = scene.CreateNode<UIButtonNode>();
            configHeaderCommonButton.Padding = Padding.GetAll(10);
            configHeaderCommonButton.SetParent(configHeaderFlexContainer);
            configHeaderCommonButton.Text = "Common";
            configHeaderCommonButton.Label.AddFontSizeOverride(StyleKeys.FontSize, 16);
            configHeaderCommonButton.Disabled = true;

            configHeaderOtherArea = scene.CreateNode<UIColorRectNode>();
            configHeaderOtherArea.SetParent(configHeaderFlexContainer);
            configHeaderOtherArea.AddColorOverride(StyleKeys.Background, Colors.BlueprintLightBlue);
            configHeaderOtherArea.Layout.FlexGrowCross = 1;
            configHeaderOtherArea.Layout.FlexGrowMain = 1;


            configListBackground = scene.CreateNode<UIColorRectNode>();
            configListBackground.SetParent(configFlexContainer);
            configListBackground.AddColorOverride(StyleKeys.Background, Colors.BlueprintLightBlue);
            configListBackground.Layout.FlexGrowCross = 1;
            configListBackground.Layout.FlexGrowMain = 1;

            configListScrollArea = scene.CreateNode<UIScrollContainer>();
            configListScrollArea.SetParent(configListBackground);
            configListScrollArea.Layout.FlexGrowCross = 1;
            configListScrollArea.Layout.FlexGrowMain = 1;

            configListScrollContent = scene.CreateNode<UIFlexboxNode>();
            configListScrollContent.SetParent(configListScrollArea);
            configListScrollContent.Layout.FlexGrowCross = 1;
            configListScrollContent.Layout.FlexGrowMain = 1;
            configListScrollContent.Padding = Padding.GetAll(10);
            configListScrollContent.Align = AlignItems.End;
            configListScrollContent.Gap = 10;
            configListScrollContent.Direction = FlexDirection.Column;

            configListFooterBackground = scene.CreateNode<UIColorRectNode>();
            configListFooterBackground.SetParent(configFlexContainer);
            configListFooterBackground.AddColorOverride(StyleKeys.Background, Colors.BlueprintLightBlue);
            configListFooterBackground.Layout.FlexGrowCross = 1;
            configListFooterBackground.Layout.FlexGrowMain = 1;
            configListFooterBackground.Justify = JustifyContent.SpaceBetween;
            configListFooterBackground.MaxSize = new(float.PositiveInfinity, 50);
            configListFooterBackground.Padding = Padding.GetAll(10);
            configListFooterBackground.Gap = 10;

            uiFooterFolderSelectedLabel = scene.CreateNode<UILabelNode>();
            uiFooterFolderSelectedLabel.SetParent(configListFooterBackground);
            uiFooterFolderSelectedLabel.AddFontSizeOverride(StyleKeys.FontSize, 16);
            uiFooterFolderSelectedLabel.VerticalAlignment = TextVerticalAlignment.Center;
            uiFooterFolderSelectedLabel.Layout.FlexGrowCross = 1;
            uiFooterFolderSelectedLabel.Layout.FlexGrowMain = 0;
            uiFooterFolderSelectedLabel.Text = "Folder Selected:";

            uiFooterFolderPathLabel = scene.CreateNode<UILabelNode>();
            uiFooterFolderPathLabel.SetParent(configListFooterBackground);
            uiFooterFolderPathLabel.AddFontSizeOverride(StyleKeys.FontSize, 16);
            uiFooterFolderPathLabel.VerticalAlignment = TextVerticalAlignment.Center;
            uiFooterFolderPathLabel.Layout.FlexGrowCross = 1;
            uiFooterFolderPathLabel.Layout.FlexGrowMain = 0;
            uiFooterFolderPathLabel.Text = " ";

            // Default Minecraft directory
            string minecraftPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                ".minecraft"
            );


            scrollFlexContentArea = scene.CreateNode<UIFlexboxNode>();
            scrollFlexContentArea.SetParent(modsListTabScrollContainer);
            scrollFlexContentArea.Direction = FlexDirection.Column;
            scrollFlexContentArea.Align = AlignItems.Start;
            scrollFlexContentArea.Gap = 10;
            scrollFlexContentArea.Padding = Padding.GetAll(10);
            scrollFlexContentArea.ClipContents = true;

            if (Path.Exists(minecraftPath))
            {
                uiFooterFolderPathLabel.Text = minecraftPath;
                currentSelectedPath = minecraftPath;
                ShowMods();
            }

            // Events
            folderSelectButton.OnPressed += OnFolderSelectPressed;


            {
                UIColorRectNode property1 = scene.CreateNode<UIColorRectNode>();
                property1.SetParent(configListScrollContent);
                property1.Layout.FlexGrowMain = 0;
                property1.Layout.FlexGrowCross = 1;
                property1.Padding = Padding.GetAll(10);
                property1.Justify = JustifyContent.SpaceBetween;
                property1.AddColorOverride(StyleKeys.Background, new(0.9f, 0.9f, 0.9f, 1));

                UILabelNode property1Label = scene.CreateNode<UILabelNode>();
                property1Label.SetParent(property1);
                property1Label.AddFontSizeOverride(StyleKeys.FontSize, 16);
                property1Label.AddColorOverride(StyleKeys.FontColor, Colors.Black);
                property1Label.VerticalAlignment = TextVerticalAlignment.Center;
                property1Label.Text = "Property 1";

                UIButtonNode property1Button = scene.CreateNode<UIButtonNode>();
                property1Button.SetParent(property1);
                property1Button.Text = "Button";
                property1Button.Label.AddFontSizeOverride(StyleKeys.FontSize, 16);
                property1Button.Padding = Padding.GetAll(10);
            }

            {
                UIColorRectNode property1 = scene.CreateNode<UIColorRectNode>();
                property1.SetParent(configListScrollContent);
                property1.Layout.FlexGrowMain = 0;
                property1.Layout.FlexGrowCross = 1;
                property1.Padding = Padding.GetAll(10);
                property1.Justify = JustifyContent.SpaceBetween;
                property1.AddColorOverride(StyleKeys.Background, new(0.9f, 0.9f, 0.9f, 1));

                UILabelNode property1Label = scene.CreateNode<UILabelNode>();
                property1Label.SetParent(property1);
                property1Label.AddFontSizeOverride(StyleKeys.FontSize, 16);
                property1Label.AddColorOverride(StyleKeys.FontColor, Colors.Black);
                property1Label.VerticalAlignment = TextVerticalAlignment.Center;
                property1Label.Text = "Property 2";

                UICheckboxNode property1Button = scene.CreateNode<UICheckboxNode>();
                property1Button.SetParent(property1);
                //property1Button.Padding = Padding.GetAll(10);
            }

            {
                UIColorRectNode property1 = scene.CreateNode<UIColorRectNode>();
                property1.SetParent(configListScrollContent);
                property1.Layout.FlexGrowMain = 0;
                property1.Layout.FlexGrowCross = 1;
                property1.Padding = Padding.GetAll(10);
                property1.Justify = JustifyContent.SpaceBetween;
                property1.AddColorOverride(StyleKeys.Background, new(0.9f, 0.9f, 0.9f, 1));

                UILabelNode property1Label = scene.CreateNode<UILabelNode>();
                property1Label.SetParent(property1);
                property1Label.AddFontSizeOverride(StyleKeys.FontSize, 16);
                property1Label.AddColorOverride(StyleKeys.FontColor, Colors.Black);
                property1Label.VerticalAlignment = TextVerticalAlignment.Center;
                property1Label.Text = "Property 3";

                UIInputFieldNode property1Button = scene.CreateNode<UIInputFieldNode>();
                property1Button.SetParent(property1);
                property1Button.Label.AddFontSizeOverride(StyleKeys.FontSize, 16);
                //property1Button.Padding = Padding.GetAll(10);
            }

            {
                UIColorRectNode property1 = scene.CreateNode<UIColorRectNode>();
                property1.SetParent(configListScrollContent);
                property1.Layout.FlexGrowMain = 0;
                property1.Layout.FlexGrowCross = 1;
                property1.Padding = Padding.GetAll(10);
                property1.Justify = JustifyContent.SpaceBetween;
                property1.AddColorOverride(StyleKeys.Background, new(0.9f, 0.9f, 0.9f, 1));

                UILabelNode property1Label = scene.CreateNode<UILabelNode>();
                property1Label.SetParent(property1);
                property1Label.AddFontSizeOverride(StyleKeys.FontSize, 16);
                property1Label.AddColorOverride(StyleKeys.FontColor, Colors.Black);
                property1Label.VerticalAlignment = TextVerticalAlignment.Center;
                property1Label.Text = "Property 3";

                var imageData = TextureHelper.LoadRGBA8("D:/MED.png");
                Texture medTexture = Texture.Create2D(imageData.Width, imageData.Height, TextureFormat.RGBA8UNorm, TextureUsage.ShaderResource);
                medTexture.GPU.Update(imageData.Data);

                UIPanelNode uIPanelNode = scene.CreateNode<UIPanelNode>();
                uIPanelNode.AddStyleBoxOverride(StyleKeys.Normal, new StyleBoxTexture() { Texture = medTexture });
                uIPanelNode.Layout.FlexGrowMain = 0;
                uIPanelNode.Layout.FlexGrowCross = 0;
                uIPanelNode.MaxSize = new Vector2(428f, 493f) * 0.5f;
                uIPanelNode.MinSize = new Vector2(428f, 493f) * 0.5f;

                uIPanelNode.SetParent(property1);
            }
        }

        private void OnFolderSelectPressed()
        {
            DialogResult res = Dialog.FolderPicker(Directory.GetCurrentDirectory());

            if (!res.IsOk)
                return;

            uiFooterFolderPathLabel.Text = res.Path;
            currentSelectedPath = res.Path;
            Console.WriteLine(res.Path);
            //Console.WriteLine("Scroll area has: " + scrollFlexContentArea.Children.Count);

            scrollFlexContentArea.ClearChildren();
            //Console.WriteLine("Scroll area has: " + scrollFlexContentArea.Children.Count);
            //Console.WriteLine("Scroll area has: " + scrollFlexContentArea.UIChildren.Count);
            //Console.WriteLine("Cleared mods list");

            ShowMods();
        }


        public void ShowMods()
        {

            List<ModInfo> mods = ModMetadataReader.GetMods(currentSelectedPath);

            foreach (ModInfo mod in mods)
            {
                UIButtonNode scrollContainerButton = scene.CreateNode<UIButtonNode>();
                scrollContainerButton.Layout.FlexGrowCross = 1;
                scrollContainerButton.Layout.FlexGrowMain = 0;
                scrollContainerButton.Justify = JustifyContent.Start;
                scrollContainerButton.Text = mod.Name;
                scrollContainerButton.Label.AddFontSizeOverride(StyleKeys.FontSize, 16);
                scrollContainerButton.Label.HorizontalAlignment = TextHorizontalAlignment.Left;
                scrollContainerButton.Padding = Padding.GetAll(10);

                if (mod.Icon != null)
                {
                    scrollContainerButton.ShowIcon = true;
                    scrollContainerButton.Gap = 10;

                    Texture iconTexture = Texture.Create2D(
                        mod.IconWidth,
                        mod.IconHeight,
                        TextureFormat.RGBA8UNorm,
                        TextureUsage.ShaderResource
                    );

                    iconTexture.GPU.Update<byte>(mod.Icon);

                    scrollContainerButton.Icon.MinSize = new(64);
                    scrollContainerButton.Icon.MaxSize = new(64);

                    scrollContainerButton.Icon.AddStyleBoxOverride(
                        StyleKeys.Normal,
                        new StyleBoxTexture()
                        {
                            Texture = iconTexture
                        }
                    );
                }

                scrollContainerButton.SetParent(scrollFlexContentArea);
            }
        }


        private float fpsUpdateTimer;
        private float fps;

        public override void OnUpdate(float deltaTime)
        {
            fpsUpdateTimer += deltaTime;

            if (fpsUpdateTimer < 0.1f)
                return;

            fpsUpdateTimer = 0f;

            fps = 1f / deltaTime;
            //uiFooterFolderPathLabel.Text = $"FPS: {fps:F0}";
        }

        public override void OnDetach()
        {
            Application.MainWindow.OnResize -= OnMainWindowResize;
        }

        private void OnMainWindowResize(int width, int height)
        {
            Engine.Instance.SceneTree.RootViewport.Resize(width, height);
        }

        public override void OnPostRender(ICommandList cmd)
        {
            cmd.SetFramebuffer(Application.MainWindow.Framebuffer);
            cmd.ClearColor(0, Colors.White);

            Engine.Renderer.PushViewport(cmd, new()
            {
                X = 0,
                Y = 0,
                Width = Application.MainWindow.Window.ClientSize.X,
                Height = Application.MainWindow.Window.ClientSize.Y
            });

            Engine.Renderer.API.RenderToScreen(
                cmd,
                Engine.Instance.SceneTree.RootViewport.OutputTexture!
            );

            Engine.Renderer.PopViewport(cmd);
        }
    }
}