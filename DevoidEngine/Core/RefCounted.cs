namespace DevoidEngine.Core
{
    public abstract class RefCounted : IDisposable
    {
        private int _refCount = 1;

        public int ReferenceCount => Volatile.Read(ref _refCount);

        public bool Reference()
        {
            while (true)
            {
                int count = Volatile.Read(ref _refCount);

                if (count == 0)
                    return false;

                if (Interlocked.CompareExchange(ref _refCount, count + 1, count) == count)
                    return true;
            }
        }

        public void Unreference()
        {
            int count = Interlocked.Decrement(ref _refCount);

            if (count < 0)
                throw new InvalidOperationException("Reference count became negative.");

            if (count == 0)
                Dispose();
        }

        public abstract void Dispose();
    }
}