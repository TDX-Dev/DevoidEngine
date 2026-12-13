namespace DevoidGPU
{
    [Flags]
    public enum CPUAccess
    {
        None = 0,
        Read = 1 << 0,
        Write = 1 << 1
    }
}
