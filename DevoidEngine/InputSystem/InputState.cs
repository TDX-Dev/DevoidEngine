namespace DevoidEngine.InputSystem
{
    public readonly record struct InputControlId(InputDeviceType DeviceType, ControlKind Kind, ushort Control);

    public class InputState
    {
        private readonly Dictionary<InputControlId, float> _values = [];
        private readonly Dictionary<InputControlId, float> _deltas = [];
        private readonly HashSet<InputControlId> _pressed = [];
        private readonly HashSet<InputControlId> _released = [];

        public void Apply(InputEvent e)
        {
            var key = new InputControlId(e.DeviceType, e.ControlKind, e.Control);

            if (e.ControlKind == ControlKind.Delta)
            {
                _deltas[key] = GetDelta(e.DeviceType, e.Control) + e.Value;
                return;
            }

            float previous = Get(e.DeviceType, e.Control, e.ControlKind);

            if (previous == 0f && e.Value != 0f)
                _pressed.Add(key);

            if (previous != 0f && e.Value == 0f)
                _released.Add(key);

            _values[key] = e.Value;
        }

        public float Get(InputDeviceType type, ushort control, ControlKind kind)
            => _values.GetValueOrDefault(new InputControlId(type, kind, control));

        public float Get(InputDeviceType type, ushort control)
            => Get(type, control, ControlKind.Axis);

        public float GetDelta(InputDeviceType type, ushort control)
            => _deltas.GetValueOrDefault(new InputControlId(type, ControlKind.Delta, control));

        public bool GetDown(InputDeviceType type, ushort control)
            => _pressed.Contains(new InputControlId(type, ControlKind.Button, control));

        public bool GetUp(InputDeviceType type, ushort control)
            => _released.Contains(new InputControlId(type, ControlKind.Button, control));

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