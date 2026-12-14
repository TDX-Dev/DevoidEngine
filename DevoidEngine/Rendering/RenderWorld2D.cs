
using DevoidEngine.InputSystem;
using DevoidEngine.UI;
using DevoidEngine.Util;
using System.Numerics;

namespace DevoidEngine.Rendering
{
    public class RenderWorld2D
    {
        private readonly List<UINode> uiRoots = [];
        private UINode? hoveredNode;

        public bool HandleInput(ref InputEvent e, Vector2 mousePosition)
        {
            if (e.DeviceType != InputDeviceType.Mouse)
                return false;

            UpdateHover(mousePosition, ref e);

            for (int i = uiRoots.Count - 1; i >= 0; i--)
            {
                UINode root = uiRoots[i];

                UIMouseDispatchResult result = root.DispatchMouseInput(ref e, mousePosition);

                if (result == UIMouseDispatchResult.Stopped)
                {
                    e.Consumed = true;
                    return true;
                }

                if (result == UIMouseDispatchResult.Passed)
                {
                    // The root received the event, but allow lower roots to receive it.
                    continue;
                }
            }

            return false;
        }

        private void UpdateHover(Vector2 mousePosition, ref InputEvent e)
        {
            UINode? nextHovered = null;

            for (int i = uiRoots.Count - 1; i >= 0; i--)
            {
                nextHovered = FindHoveredNode(uiRoots[i], mousePosition);
                if (nextHovered != null)
                    break;
            }

            if (hoveredNode == nextHovered)
                return;

            if (hoveredNode != null)
            {
                hoveredNode.OnMouseLeaveEvent(ref e);
                if (!e.Consumed)
                    hoveredNode.OnMouseLeave?.Invoke();

                hoveredNode.State &= ~UIState.Hover;
            }

            hoveredNode = nextHovered;

            if (hoveredNode != null)
            {
                hoveredNode.State |= UIState.Hover;
                hoveredNode.OnMouseEnterEvent(ref e);
                if (!e.Consumed)
                    hoveredNode.OnMouseEnter?.Invoke();
            }
        }

        private static UINode? FindHoveredNode(UINode node, Vector2 mousePosition)
        {
            if (!node.Visible || !node.ContainsPoint(mousePosition))
                return null;

            for (int i = node.UIChildren.Count - 1; i >= 0; i--)
            {
                UINode? child = FindHoveredNode(node.UIChildren[i], mousePosition);

                if (child != null)
                    return child;
            }

            return node.MouseFilter == UIMouseFilterMode.Ignore ? null : node;
        }

        private static bool RectContains(Rect rect, Vector2 point)
        {
            return point.X >= rect.Position.X &&
                   point.Y >= rect.Position.Y &&
                   point.X < rect.Position.X + rect.Size.X &&
                   point.Y < rect.Position.Y + rect.Size.Y;
        }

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
