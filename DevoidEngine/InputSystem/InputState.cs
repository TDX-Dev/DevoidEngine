namespace DevoidEngine.InputSystem
{
    public class InputState
    {
        private readonly Dictionary<(InputDeviceType, ushort), float> _values = [];
        private readonly Dictionary<(InputDeviceType, ushort), float> _deltas = [];
        private readonly HashSet<(InputDeviceType, ushort)> _pressed = [];
        private readonly HashSet<(InputDeviceType, ushort)> _released = [];

        public void Apply(InputEvent e)
        {
            var key = (e.DeviceType, e.Control);

            if (e.ControlKind == ControlKind.Delta)
            {
                _deltas[key] = GetDelta(e.DeviceType, e.Control) + e.Value;
                return;
            }

            float previous = Get(e.DeviceType, e.Control);

            if (previous == 0f && e.Value != 0f)
                _pressed.Add(key);

            if (previous != 0f && e.Value == 0f)
                _released.Add(key);

            _values[key] = e.Value;
        }

        public float Get(InputDeviceType type, ushort control)
            => _values.GetValueOrDefault((type, control));

        public float GetDelta(InputDeviceType type, ushort control)
            => _deltas.GetValueOrDefault((type, control));

        public bool GetDown(InputDeviceType type, ushort control)
            => _pressed.Contains((type, control));

        public bool GetUp(InputDeviceType type, ushort control)
            => _released.Contains((type, control));

        public void BeginFrame()
        {
            _deltas.Clear();
            _pressed.Clear();
            _released.Clear();
        }

        public void Clear()
        {
            _values.Clear();
            _deltas.Clear();
            _pressed.Clear();
            _released.Clear();
        }
    }
}
