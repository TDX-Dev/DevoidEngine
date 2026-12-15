using DevoidEngine.Util;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace DevoidEngine.Core
{
    public struct WindowSpecification
    {
        public string Title;

        public int Width;
        public int Height;

        public int MinWidth;
        public int MinHeight;

        public bool Resizable;
        public bool StartVisible;
        public bool StartFocused;
        public bool StartCentered;

        public bool Transparency;
        public bool Vsync;
    }
    public class Window : NativeWindow
    {
        public IntPtr Handle => GetWindowHandle();

        public event Action<int, int>? OnWindowResize;
        public event Action<char>? OnWindowTextInput;
        public event Action<Keys, int, KeyModifiers, bool>? OnWindowKeyDown;
        public event Action<Keys, int, KeyModifiers, bool>? OnWindowKeyUp;

        public Window(WindowSpecification specification) : base(new NativeWindowSettings()
        {
            API = ContextAPI.NoAPI,
            AutoLoadBindings = false,

            StartVisible = specification.StartVisible,
            StartFocused = specification.StartFocused,
            IsEventDriven = false,
            TransparentFramebuffer = specification.Transparency,

            ClientSize = new Vector2i(specification.Width, specification.Height),
            MinimumClientSize = new Vector2i(specification.MinWidth, specification.MinHeight),

            WindowBorder = specification.Resizable ? WindowBorder.Resizable : WindowBorder.Fixed,

            Title = specification.Title,
            Vsync = specification.Vsync ? VSyncMode.On : VSyncMode.Off,

        }
        )
        {
            if (specification.StartCentered)
                CenterWindow();
            WindowUtil.EnableDarkMode(Handle);
            WindowUtil.SetWindowCornerPreference(Handle, WindowUtil.DwmWindowCornerPreference.DoNotRound);

            this.Resize += Window_Resize;
            this.TextInput += Window_TextInput;
            this.KeyDown += Window_KeyDown;
            this.KeyUp += Window_KeyUp;
        }

        private void Window_KeyUp(KeyboardKeyEventArgs obj)
        {
            OnWindowKeyUp?.Invoke(obj.Key, obj.ScanCode, obj.Modifiers, obj.IsRepeat);
        }

        private void Window_KeyDown(KeyboardKeyEventArgs obj)
        {
            OnWindowKeyDown?.Invoke(obj.Key, obj.ScanCode, obj.Modifiers, obj.IsRepeat);
        }

        private void Window_Resize(ResizeEventArgs obj)
        {
            OnWindowResize?.Invoke(obj.Width, obj.Height);
        }

        private void Window_TextInput(TextInputEventArgs e)
        {
            OnWindowTextInput?.Invoke((char)e.Unicode);
        }

        public void PumpEvents() => ProcessEvents(0);

        public IntPtr GetWindowHandle()
        {
            unsafe
            {
                return GLFW.GetWin32Window(WindowPtr);
            }
        }
    }
}
