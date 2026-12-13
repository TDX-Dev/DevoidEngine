
using DevoidEngine.UI;
using DevoidEngine.Util;
using System.Numerics;

namespace DevoidEngine.Rendering
{
    public class RenderWorld2D
    {
        private readonly List<UINode> uiRoots = [];

        public void UINodeSetParent(UINode node, UINode? parent)
        {
            if (parent == null)
            {
                if (!uiRoots.Contains(node))
                    uiRoots.Add(node);
            }
            else
            {
                uiRoots.Remove(node);
            }

            node.LayoutDirty |= LayoutDirtyFlags.Measure | LayoutDirtyFlags.Arrange;
        }

        public void UINodeRemove(UINode node)
        {
            uiRoots.Remove(node);

            foreach (UINode child in node.UIChildren.ToArray())
                UINodeRemove(child);
        }

        public void UpdateLayout(Vector2 viewportSize, bool isResize = false)
        {
            foreach (UINode root in uiRoots)
            {
                if (isResize)
                    root.LayoutDirty |= LayoutDirtyFlags.Measure | LayoutDirtyFlags.Arrange;

                if ((root.LayoutDirty & LayoutDirtyFlags.Measure) != 0)
                    root.Measure(viewportSize);
            }

            foreach (UINode root in uiRoots)
            {
                if ((root.LayoutDirty & LayoutDirtyFlags.Arrange) != 0)
                {
                    Rect rootRect = ResolveRootRect(root, viewportSize);
                    root.Arrange(rootRect);
                }
            }
        }

        private static Rect ResolveRootRect(UINode root, Vector2 viewportSize)
        {
            return root.RootMode switch
            {
                RootSizeMode.FixedSize when root.ExplicitSize.HasValue =>
                    new Rect(root.Offset, root.ExplicitSize.Value),

                RootSizeMode.ContentFit =>
                    new Rect(root.Offset, root.DesiredSize),

                _ => new Rect(Vector2.Zero, viewportSize)
            };
        }

    }
}
