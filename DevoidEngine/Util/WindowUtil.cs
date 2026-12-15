using OpenTK.Windowing.Common.Input;
using System.Runtime.InteropServices;

namespace DevoidEngine.Util
{
    internal static partial class WindowUtil
    {
        private const int DwmwaUseImmersiveDarkMode = 20;
        private const int DwmwaWindowCornerPreference = 33;

        public enum PreferredAppMode
        {
            Default,
            AllowDark,
            ForceDark,
            ForceLight,
            Max
        }

        public enum DwmWindowCornerPreference
        {
            Default = 0,
            DoNotRound = 1,
            Round = 2,
            RoundSmall = 3
        }

        [LibraryImport("dwmapi.dll", SetLastError = true)]
        private static partial int DwmSetWindowAttribute(
            IntPtr hwnd,
            int attr,
            [MarshalAs(UnmanagedType.Bool)] ref bool attrValue,
            int attrSize
        );

        [LibraryImport("dwmapi.dll", SetLastError = true)]
        private static partial int DwmSetWindowAttribute(
            IntPtr hwnd,
            int attr,
            ref int attrValue,
            int attrSize
        );

        [LibraryImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [LibraryImport("kernel32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
        private static partial IntPtr LoadLibraryExW(
            string lpLibFileName,
            IntPtr hFile,
            uint dwFlags
        );

        [LibraryImport("kernel32.dll", SetLastError = true)]
        private static partial IntPtr GetProcAddress(
            IntPtr hModule,
            [MarshalAs(UnmanagedType.LPStr)] string procName
        );

        private delegate PreferredAppMode SetPreferredAppModeDelegate(PreferredAppMode appMode);

        public static unsafe void EnableDarkMode(IntPtr hwnd)
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) != true)
            {
                Console.WriteLine("Engine not running on windows, skipping dark titlebar.");
                return;
            }

            IntPtr windowHandle = hwnd;

            bool darkModeEnabled = true;
            int hr = DwmSetWindowAttribute(
                windowHandle,
                DwmwaUseImmersiveDarkMode,
                ref darkModeEnabled,
                Marshal.SizeOf<bool>()
            );

            if (hr < 0)
            {
                Console.WriteLine($"DwmSetWindowAttribute failed: 0x{hr:X}");
                return;
            }
            //ShowWindow(windowHandle, 2); // SW_MINIMIZE
            //ShowWindow(windowHandle, 9); // SW_RESTORE

            IntPtr hUxtheme = LoadLibraryExW("uxtheme.dll", IntPtr.Zero, 0x00001000); // LOAD_LIBRARY_SEARCH_SYSTEM32

            if (hUxtheme != IntPtr.Zero)
            {
                IntPtr procAddress = GetProcAddress(hUxtheme, "#135");
                if (procAddress != IntPtr.Zero)
                {
                    SetPreferredAppModeDelegate setPreferredAppMode = Marshal.GetDelegateForFunctionPointer<SetPreferredAppModeDelegate>(procAddress);
                    setPreferredAppMode(PreferredAppMode.ForceDark);
                }
            }
        }
        public static void SetWindowCornerPreference(IntPtr hwnd, DwmWindowCornerPreference preference)
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) != true)
            {
                Console.WriteLine("Engine not running on windows, skipping sharp corner config.");
                return;
            }

            int value = (int)preference;
            int hr = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref value, sizeof(int));

            if (hr < 0)
                Console.WriteLine($"DwmSetWindowAttribute failed: 0x{hr:X}");
        }
        public static MouseCursor ConvertCursorShape(DevoidEngine.Core.CursorShape shape)
        {
            return shape switch
            {
                Core.CursorShape.Arrow => MouseCursor.Default,
                Core.CursorShape.ResizeEw => MouseCursor.ResizeEW,
                Core.CursorShape.ResizeNs => MouseCursor.ResizeNS,
                _ => MouseCursor.Default,
            };
        }
    }
}
