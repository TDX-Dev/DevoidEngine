namespace DevoidGPU
{
    public struct IndexBufferDescription
    {
        public ulong Size;
        public IndexFormat Format;

        public BufferBind Bind;
        public ResourceUsage Usage;
        public CPUAccess CpuAccess;

        public IntPtr InitialData;
    }
}
