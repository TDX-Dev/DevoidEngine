namespace DevoidEngine.UI
{
    [Flags]
    public enum LayoutDirtyFlags
    {
        None = 0,
        Measure = 1 << 0,
        Arrange = 1 << 1,
        Children = 1 << 2,
    }
}
