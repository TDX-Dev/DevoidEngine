using DevoidEngine.UI.ThemeSystem.Styleboxes;

namespace DevoidEngine.UI
{
    public class UITextureRectNode : UINode
    {
        public override string TypeName => "TextureRectNode";

        public override void Draw()
        {
            StyleBox? styleBox = GetStateStyleBox();

            if (styleBox is StyleBoxTexture sboxTextured)
            {
                DrawRectTextured(
                    Rect,
                    sboxTextured.Texture,
                    sboxTextured.Modulate
                );
            }
        }

    }
}
