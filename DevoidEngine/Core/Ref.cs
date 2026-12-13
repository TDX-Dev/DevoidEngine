namespace DevoidEngine.Core
{
    public sealed class Ref<T> : IDisposable where T : RefCounted
    {
        private T? _value;

        public T Value => _value ?? throw new ObjectDisposedException(nameof(Ref<>));

        public Ref(T value)
        {
            ObjectDisposedException.ThrowIf(!value.Reference(), nameof(value));

            _value = value;
        }

        public Ref<T> Clone()
        {
            return new Ref<T>(Value);
        }

        public void Dispose()
        {
            T? value = Interlocked.Exchange(ref _value, null);

            value?.Unreference();

            GC.SuppressFinalize(this);
        }

        ~Ref()
        {
            Dispose();
        }
    }
}