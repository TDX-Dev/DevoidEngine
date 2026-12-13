namespace DevoidGPU
{
    public struct BufferDescription
    {
        public ulong Size;
        public int Stride;

        public BufferBind Bind;
        public ResourceUsage Usage;

        public CPUAccess CpuAccess;

        public IntPtr InitialData;
    }
}
