namespace DevoidEngine.UI
{
    public enum RootSizeMode
    {
        FillViewport, // Fullscreen: (0, 0) to viewportSize
        FixedSize,    // Explicit Vector2 size at Offset
        ContentFit    // Shrink-wrap to DesiredSize (like a tooltip/popup)
    }
}
