
using DevoidEngine.InputSystem;
using DevoidEngine.InputSystem.InputDevices;
using DevoidEngine.UI;
using DevoidEngine.Util;
using System.Numerics;

namespace DevoidEngine.Rendering
{
    public class RenderWorld2D
    {
        private readonly List<UINode> uiRoots = [];

        public UINode? FocusedNode => focusedNode;
        private UINode? hoveredNode;
        private UINode? pressedNode;
        private UINode? focusedNode;
        private UINode? dragTarget;
        private bool mousePressed;
        public void SetFocus(UINode? node)
        {
            if (focusedNode == node)
                return;

            if (node != null && !node.Visible)
                return;

            UINode? previous = focusedNode;
            focusedNode = node;

            if (previous != null)
            {
                previous.SetState(UIState.Focused, false);
                previous.OnFocusExited();
            }

            if (focusedNode != null)
            {
                focusedNode.SetState(UIState.Focused, true);
                focusedNode.OnFocusEntered();
            }
        }

        public void ClearFocus()
        {
            SetFocus(null);
        }

        private void UpdateFocus(UINode? node)
        {
            if (node == null || !node.Focusable || !node.Visible)
            {
                ClearFocus();
                return;
            }

            SetFocus(node);
        }

        public bool HandleInput(ref InputEvent e, Vector2 mousePosition)
        {
            if (e.DeviceType != InputDeviceType.Mouse)
            {
                if (focusedNode != null)
                {
                    focusedNode.DispatchUIInput(ref e);
                    return e.Consumed;
                }

                for (int i = uiRoots.Count - 1; i >= 0; i--)
                {
                    if (uiRoots[i].DispatchUIInput(ref e))
                        return true;
                }

                return false;
            }

            bool isMouseMotion =
                e.EventType == InputEventType.Axis &&
                e.ControlKind == ControlKind.Delta &&
                e.Control != (ushort)MouseAxis.ScrollX &&
                e.Control != (ushort)MouseAxis.ScrollY;

            bool isMouseButton =
                e.EventType == InputEventType.Button &&
                e.ControlType == InputValueType.Bool;

            if (isMouseMotion && mousePressed && dragTarget != null)
            {
                dragTarget.DispatchMouseDrag(ref e, mousePosition);
                return e.Consumed;
            }

            // Route mouse release to the node that received the original press.
            if (isMouseButton && e.Value == 0f && mousePressed)
            {
                UpdateHover(mousePosition, ref e);

                pressedNode?.SetState(UIState.Pressed, false);

                dragTarget?.DispatchMouseUp(ref e);

                mousePressed = false;
                dragTarget = null;
                pressedNode = null;

                return e.Consumed;
            }

            UpdateHover(mousePosition, ref e);

            if (isMouseButton && e.Value != 0f && !mousePressed)
            {
                mousePressed = true;
            }

            if (isMouseButton && e.Value != 0f)
            {
                UINode? clickedNode = null;

                for (int i = uiRoots.Count - 1; i >= 0; i--)
                {
                    clickedNode = FindHoveredNode(uiRoots[i], mousePosition);

                    if (clickedNode != null)
                        break;
                }

                UpdateFocus(clickedNode);
            }

            for (int i = uiRoots.Count - 1; i >= 0; i--)
            {
                UIMouseDispatchResult result = uiRoots[i].DispatchMouseInput(ref e, mousePosition);



                //if (isMouseButton && e.Value != 0f && !mousePressed)
                //{
                //    mousePressed = true;

                //    if (result != UIMouseDispatchResult.Ignored)
                //        dragTarget = FindHoveredNode(uiRoots[i], mousePosition);
                //}

                if (isMouseButton && e.Value != 0f && pressedNode == null && result != UIMouseDispatchResult.Ignored)
                {
                    pressedNode = FindHoveredNode(uiRoots[i], mousePosition);

                    pressedNode?.SetState(UIState.Pressed, true);

                    dragTarget = pressedNode;
                }

                if (result == UIMouseDispatchResult.Stopped)
                {
                    e.Consumed = true;
                    return true;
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

                hoveredNode.SetState(UIState.Hover, false);
            }

            hoveredNode = nextHovered;

            if (hoveredNode != null)
            {
                hoveredNode.SetState(UIState.Hover, true);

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

                if (child != null && child.MouseFilter == UIMouseFilterMode.Stop)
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
