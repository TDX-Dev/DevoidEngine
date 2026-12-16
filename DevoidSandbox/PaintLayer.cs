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
        private UIColorRectNode configListBackground = null!;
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

            configListBackground = scene.CreateNode<UIColorRectNode>();
            configListBackground.SetParent(configFlexContainer);
            configListBackground.AddColorOverride(StyleKeys.Background, Colors.BlueprintLightBlue);
            configListBackground.Layout.FlexGrowCross = 1;
            configListBackground.Layout.FlexGrowMain = 1;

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
            uiFooterFolderSelectedLabel.Text = "Folder Selected: ";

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
                uiFooterFolderPathLabel.Text = "Folder Selected: " + minecraftPath;
                currentSelectedPath = minecraftPath;
                ShowMods();
            }

            // Events
            folderSelectButton.OnPressed += OnFolderSelectPressed;
        }

        private void OnFolderSelectPressed()
        {
            DialogResult res = Dialog.FolderPicker(Directory.GetCurrentDirectory());

            if (!res.IsOk)
                return;

            Console.WriteLine("Folder selected: " + res.Path);

            uiFooterFolderPathLabel.Text = "Folder Selected: " + res.Path;
            ShowMods();
        }

        public void ShowMods()
        {
            string[] files = Directory.GetFiles(Path.Join(currentSelectedPath, "/mods"));


            for (int i = 0; i < files.Length; i++)
            {
                string modFile = files[i];
                if (modFile.Substring(modFile.Length - 3, 3) == "jar")
                {
                    Console.WriteLine(modFile);
                }


                List<ModInfo> mods = ModMetadataReader.GetMods(modFile);

                for (int j = 0; j < mods.Count; j++)
                {
                    ModInfo mod = mods[j];

                    UIButtonNode scrollContainerButton = scene.CreateNode<UIButtonNode>();
                    scrollContainerButton.Layout.FlexGrowCross = 1;
                    scrollContainerButton.Layout.FlexGrowMain = 0;
                    scrollContainerButton.Text = mod.Name;
                    scrollContainerButton.Label.AddFontSizeOverride(StyleKeys.FontSize, 16);
                    scrollContainerButton.Label.HorizontalAlignment = TextHorizontalAlignment.Left;
                    scrollContainerButton.Padding = Padding.GetAll(10);

                    if (mod.Icon != null)
                    {
                        scrollContainerButton.ShowIcon = true;
                        scrollContainerButton.Gap = 10;

                        Texture iconTexture = Texture.Create2D(mod.IconHeight, mod.IconWidth, TextureFormat.RGBA8UNorm, TextureUsage.ShaderResource);
                        iconTexture.GPU.Update<byte>(mod.Icon);

                        scrollContainerButton.Icon.MinSize = new(64);
                        scrollContainerButton.Icon.MaxSize = new(64);

                        scrollContainerButton.Icon.AddStyleBoxOverride(StyleKeys.Normal, new StyleBoxTexture()
                        {
                            Texture = iconTexture
                        });
                    }

                    scrollContainerButton.SetParent(scrollFlexContentArea);
                }
            }


            //List<ModInfo> mods = ModMetadataReader.GetMods(Path.Join(currentSelectedPath, "/mods"));

            //for (int i = 0; i < mods.Count; i++)
            //{
            //    ModInfo mod = mods[i];

            //    UIButtonNode scrollContainerLabel = scene.CreateNode<UIButtonNode>();
            //    scrollContainerLabel.Layout.FlexGrowCross = 1;
            //    scrollContainerLabel.Layout.FlexGrowMain = 0;
            //    scrollContainerLabel.Text = mod.Name;

            //    scrollContainerLabel.SetParent(scrollFlexContentArea);
            //}
            //foreach (var child in modsListTabScrollContainer.Children)
            //{
            //    child.SetParent(null);
            //}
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