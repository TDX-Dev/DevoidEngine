using DevoidEngine.Core;
using DevoidEngine.InputSystem.InputDevices;
using System.Numerics;

namespace DevoidEngine.InputSystem
{
    public class Input
    {
        public InputBackend Backend = new();
        public InputRouter Router = new();
        public InputState State = new();
        public InputMap Map = new();

        private static Window currentWindow = null!;

        public Input()
        {

        }

        public void UpdateInputProviderWindow(Window window)
        {
            currentWindow = window;
            Backend.AddInputDevice(new KeyboardInputHandler(currentWindow.KeyboardState));
            Backend.AddInputDevice(new MouseInputHandler(currentWindow.MouseState));
            Backend.AddInputDevice(new GamepadInputHandler(currentWindow.JoystickStates));

            window.OnWindowTextInput += TextInput;
        }

        public void LoadInputActions(List<InputAction> inputActions)
        {
            Map = new InputMap();

            foreach (var action in inputActions)
            {
                foreach (var binding in action.Bindings)
                {
                    Map.Bind(action.Name, binding);
                }
            }
        }

        public void Update(SceneTree? tree = null)
        {
            State.BeginFrame();
            Backend.UpdateInput();

            List<InputEvent> events = Backend.GetEvents();

            for (int i = 0; i < events.Count; i++)
            {
                InputEvent e = events[i];

                State.Apply(e);

                if (!Router.Route(ref e))
                    tree?.Input(ref e);
            }

            Backend.ClearEvents();
        }

        public void TextInput(char input)
        {
            Backend.Emit(new InputEvent
            {
                EventType = InputEventType.Text,
                DeviceType = InputDeviceType.Keyboard,
                Character = (char)input
            });
        }

        public void AddBinding(string action, InputBinding binding)
        {
            Map.Bind(action, binding);
        }

        public float GetAction(string action)
            => Map.Evaluate(action, State);

        public bool GetActionDown(string action)
            => Map.EvaluateDown(action, State);

        public bool GetActionUp(string action)
            => Map.EvaluateUp(action, State);

        public bool GetKey(Keys key) => State.Get(InputDeviceType.Keyboard, (ushort)key, ControlKind.Button) != 0f;

        public bool GetKeyDown(Keys key)
        {
            return State.GetDown(InputDeviceType.Keyboard, (ushort)key);
        }

        public bool GetKeyUp(Keys key)
        {
            return State.GetUp(InputDeviceType.Keyboard, (ushort)key);
        }

        public Vector2 MousePosition
        {
            get
            {
                return new Vector2(
                    State.Get(InputDeviceType.Mouse, (ushort)MouseAxis.X),
                    State.Get(InputDeviceType.Mouse, (ushort)MouseAxis.Y));
            }
        }

        public Vector2 MouseDelta
        {
            get
            {
                return new Vector2(
                    State.Get(InputDeviceType.Mouse, (ushort)MouseAxis.DeltaX),
                    State.Get(InputDeviceType.Mouse, (ushort)MouseAxis.DeltaY));
            }
        }
        public Vector2 MouseScroll
        {
            get => new(
                State.GetDelta(InputDeviceType.Mouse, (ushort)MouseAxis.ScrollX),
                State.GetDelta(InputDeviceType.Mouse, (ushort)MouseAxis.ScrollY));
        }

        public bool GetMouseButton(MouseButton button) => State.Get(InputDeviceType.Mouse, (ushort)button, ControlKind.Button) != 0f;

        public bool GetMouseButtonDown(MouseButton button)
        {
            return State.GetDown(
                InputDeviceType.Mouse,
                (ushort)button);
        }

        public bool GetMouseButtonUp(MouseButton button)
        {
            return State.GetUp(
                InputDeviceType.Mouse,
                (ushort)button);
        }
    }
}
