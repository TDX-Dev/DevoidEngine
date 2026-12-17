
using OpenTK.Windowing.GraphicsLibraryFramework;
using System.Diagnostics;

namespace DevoidEngine.InputSystem.InputDevices
{
    internal class KeyboardInputHandler : InputDeviceHandler
    {
        private readonly KeyboardState _state;
        private readonly Keys[] _keys;
        private readonly HashSet<Keys> _previous;
        private readonly Dictionary<Keys, long> _nextRepeatTime = [];

        private uint _deviceId = 0;

        public float InitialRepeatDelay = 0.5f;
        public float RepeatInterval = 0.03f;

        public KeyboardInputHandler(KeyboardState state)
        {
            _state = state;
            _previous = [];
            _keys = Enum.GetValues<Keys>();
        }

        public override void Register(InputBackend backend)
        {
            InputDeviceLayout layout = new()
            {
                Name = "Keyboard0",
                DeviceType = InputDeviceType.Keyboard
            };

            _deviceId = backend.InputDeviceRegistry.RegisterDevice(layout);
        }

        public override void Update(InputBackend backend)
        {
            long now = Stopwatch.GetTimestamp();

            foreach (Keys key in _keys)
            {
                if (key == InputDevices.Keys.Unknown)
                    continue;

                var okey = (OpenTK.Windowing.GraphicsLibraryFramework.Keys)key;
                bool isDown = _state.IsKeyDown(okey);
                bool wasDown = _previous.Contains(key);

                if (isDown && !wasDown)
                {
                    // Initial key press.
                    EmitKeyEvent(backend, key, 1f);

                    _previous.Add(key);

                    // Schedule the first repeat.
                    _nextRepeatTime[key] = now + ToTimestampTicks(InitialRepeatDelay);
                }
                else if (isDown && wasDown)
                {
                    // Key is being held.
                    if (_nextRepeatTime.TryGetValue(key, out long nextRepeat) && now >= nextRepeat)
                    {
                        EmitKeyEvent(backend, key, 1f);

                        // Schedule the next repeat.
                        _nextRepeatTime[key] = now + ToTimestampTicks(RepeatInterval);
                    }
                }
                else if (!isDown && wasDown)
                {
                    // Key released.
                    EmitKeyEvent(backend, key, 0f);

                    _previous.Remove(key);
                    _nextRepeatTime.Remove(key);
                }
            }
        }

        private void EmitKeyEvent(InputBackend backend, Keys key, float value)
        {
            backend.Emit(new InputEvent
            {
                DeviceId = _deviceId,
                DeviceType = InputDeviceType.Keyboard,
                EventType = InputEventType.Button,
                ControlKind = ControlKind.Button,
                Control = (ushort)key,
                Value = value
            });
        }

        private static long ToTimestampTicks(float seconds)
        {
            return (long)(Stopwatch.Frequency * Math.Max(0f, seconds));
        }
    }
}
