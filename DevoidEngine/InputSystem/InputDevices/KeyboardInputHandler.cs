using OpenTK.Windowing.GraphicsLibraryFramework;

namespace DevoidEngine.InputSystem.InputDevices
{
    internal class KeyboardInputHandler : InputDeviceHandler
    {
        private readonly KeyboardState _state;
        private readonly Keys[] _keys;
        private readonly HashSet<Keys> _previous;
        private uint _deviceId = 0;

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
            foreach (Keys key in _keys)
            {
                if (key == InputDevices.Keys.Unknown)
                    continue;

                var okey = (OpenTK.Windowing.GraphicsLibraryFramework.Keys)key;
                bool isDown = _state.IsKeyDown(okey);

                bool wasDown = _previous.Contains(key);

                if (isDown && !wasDown)
                {
                    backend.Emit(new InputEvent
                    {
                        DeviceId = _deviceId,
                        DeviceType = InputDeviceType.Keyboard,
                        ControlKind = ControlKind.Button,
                        Control = (ushort)key,
                        Value = 1f
                    });

                    _previous.Add(key);
                }
                else if (!isDown && wasDown)
                {
                    backend.Emit(new InputEvent
                    {
                        DeviceId = _deviceId,
                        DeviceType = InputDeviceType.Keyboard,
                        ControlKind = ControlKind.Button,
                        Control = (ushort)key,
                        Value = 0f
                    });

                    _previous.Remove(key);
                }
            }
        }
    }
}