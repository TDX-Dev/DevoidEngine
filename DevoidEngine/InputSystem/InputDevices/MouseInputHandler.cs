using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace DevoidEngine.InputSystem.InputDevices
{
    internal class MouseInputHandler : InputDeviceHandler
    {
        private readonly MouseState _state;
        private uint _deviceId = 0;

        private readonly MouseButton[] _buttons;
        private readonly HashSet<MouseButton> _previousButtons;

        private Vector2 _previousPosition;
        private Vector2 _previousScroll;
        public MouseInputHandler(MouseState mouseState)
        {
            _state = mouseState;
            _buttons = Enum.GetValues<MouseButton>();
            _previousPosition = _state.Position;

            _previousButtons = [];
        }

        public override void Register(InputBackend backend)
        {
            InputDeviceLayout layout = new()
            {
                Name = "Mouse0",
                DeviceType = InputDeviceType.Mouse
            };

            _deviceId = backend.InputDeviceRegistry.RegisterDevice(layout);

            _previousScroll = _state.Scroll;

            //backend.Emit(new InputEvent
            //{
            //    DeviceId = _deviceId,
            //    DeviceType = InputDeviceType.Mouse,
            //    Control = (ushort)MouseAxis.X,
            //    Value = _previousPosition.X,
            //    EventType = InputEventType.Axis,
            //    ControlType = InputValueType.Float,
            //    ControlKind = ControlKind.Axis
            //});

            //backend.Emit(new InputEvent
            //{
            //    DeviceId = _deviceId,
            //    DeviceType = InputDeviceType.Mouse,
            //    Control = (ushort)MouseAxis.Y,
            //    Value = _previousPosition.Y,
            //    EventType = InputEventType.Axis,
            //    ControlType = InputValueType.Float,
            //    ControlKind = ControlKind.Axis
            //});
        }

        public override void Update(InputBackend backend)
        {
            foreach (MouseButton button in _buttons)
            {
                bool isDown = _state.IsButtonDown((OpenTK.Windowing.GraphicsLibraryFramework.MouseButton)button);
                bool wasDown = _previousButtons.Contains(button);

                if (isDown && !wasDown)
                {
                    backend.Emit(new InputEvent
                    {
                        DeviceId = _deviceId,
                        DeviceType = InputDeviceType.Mouse,
                        Control = (ushort)button,
                        Value = 1f,
                        EventType = InputEventType.Button,
                        ControlType = InputValueType.Bool,
                        ControlKind = ControlKind.Button
                    });

                    _previousButtons.Add(button);
                }
                else if (!isDown && wasDown)
                {
                    backend.Emit(new InputEvent
                    {
                        DeviceId = _deviceId,
                        DeviceType = InputDeviceType.Mouse,
                        Control = (ushort)button,
                        Value = 0f,
                        EventType = InputEventType.Button,
                        ControlType = InputValueType.Bool,
                        ControlKind = ControlKind.Button
                    });

                    _previousButtons.Remove(button);
                }
            }

            Vector2 currentPos = _state.Position;
            Vector2 delta = currentPos - _previousPosition;

            if (delta.X != 0f)
            {
                backend.Emit(new InputEvent
                {
                    DeviceId = _deviceId,
                    DeviceType = InputDeviceType.Mouse,
                    Control = (ushort)MouseAxis.DeltaX,
                    Value = delta.X,
                    EventType = InputEventType.Axis,
                    ControlType = InputValueType.Float,
                    ControlKind = ControlKind.Delta
                });
            }

            if (delta.Y != 0f)
            {
                backend.Emit(new InputEvent
                {
                    DeviceId = _deviceId,
                    DeviceType = InputDeviceType.Mouse,
                    Control = (ushort)MouseAxis.DeltaY,
                    Value = delta.Y,
                    EventType = InputEventType.Axis,
                    ControlType = InputValueType.Float,
                    ControlKind = ControlKind.Delta
                });
            }

            if (currentPos.X != _previousPosition.X)
            {
                backend.Emit(new InputEvent
                {
                    DeviceId = _deviceId,
                    DeviceType = InputDeviceType.Mouse,
                    Control = (ushort)MouseAxis.X,
                    Value = currentPos.X,
                    EventType = InputEventType.Axis,
                    ControlType = InputValueType.Float,
                    ControlKind = ControlKind.Axis
                });
            }

            if (currentPos.Y != _previousPosition.Y)
            {
                backend.Emit(new InputEvent
                {
                    DeviceId = _deviceId,
                    DeviceType = InputDeviceType.Mouse,
                    Control = (ushort)MouseAxis.Y,
                    Value = currentPos.Y,
                    EventType = InputEventType.Axis,
                    ControlType = InputValueType.Float,
                    ControlKind = ControlKind.Axis
                });
            }

            _previousPosition = currentPos;

            Vector2 scrollDelta = _state.ScrollDelta;

            if (scrollDelta.X != 0f)
            {
                backend.Emit(new InputEvent
                {
                    DeviceId = _deviceId,
                    DeviceType = InputDeviceType.Mouse,
                    Control = (ushort)MouseAxis.ScrollX,
                    Value = scrollDelta.X,
                    EventType = InputEventType.Axis,
                    ControlType = InputValueType.Float,
                    ControlKind = ControlKind.Delta
                });
            }

            if (scrollDelta.Y != 0f)
            {
                backend.Emit(new InputEvent
                {
                    DeviceId = _deviceId,
                    DeviceType = InputDeviceType.Mouse,
                    Control = (ushort)MouseAxis.ScrollY,
                    Value = scrollDelta.Y,
                    EventType = InputEventType.Axis,
                    ControlType = InputValueType.Float,
                    ControlKind = ControlKind.Delta
                });
            }
        }
    }
}
