using System.Runtime.InteropServices;
using static SilentCity.Game.User32;

namespace SilentCity.Game;

/// <summary>
/// A plain Win32 window. It has no controls, so NVDA reads its title on focus
/// and passes every key straight through to the game.
/// </summary>
internal sealed class GameWindow : IDisposable
{
    private const string ClassName = "SilentCityGameWindow";
    private readonly WndProc _proc; // kept alive for the window's lifetime
    private readonly IntPtr _hwnd;

    public bool IsOpen { get; private set; } = true;

    /// <summary>(virtualKey, isAutoRepeat)</summary>
    public event Action<int, bool>? KeyDown;
    public event Action<int>? KeyUp;
    public event Action? FocusLost;
    public event Action? FocusGained;
    /// <summary>Relative mouse movement in counts (dx, dy).</summary>
    public event Action<int, int>? MouseMoved;
    /// <summary>(button, down): 0 left, 1 right, 2 middle, 3 back side button, 4 forward side button.</summary>
    public event Action<int, bool>? MouseButton;
    /// <summary>Wheel delta (120 per notch, positive = away from you).</summary>
    public event Action<int>? MouseWheel;
    /// <summary>A typed character (only while <see cref="TextMode"/> is on).</summary>
    public event Action<char>? CharTyped;
    /// <summary>Typing into a text field: keys are translated to characters (and NVDA echoes them).</summary>
    public bool TextMode { get; set; }

    public bool Focused { get; private set; } = true;
    public bool MouseCaptured { get; private set; }

    private readonly byte[] _rawBuffer = new byte[64];
    private int _lastAbsX = -1, _lastAbsY = -1;

    public GameWindow(string title)
    {
        _proc = WindowProc;
        var instance = GetModuleHandleW(null);
        var wc = new WNDCLASSEX
        {
            cbSize = (uint)Marshal.SizeOf<WNDCLASSEX>(),
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_proc),
            hInstance = instance,
            hCursor = LoadCursorW(IntPtr.Zero, new IntPtr(32512)),
            hbrBackground = GetStockObject(4), // black
            lpszClassName = ClassName,
        };
        if (RegisterClassExW(ref wc) == 0)
            throw new InvalidOperationException("RegisterClassEx failed: " + Marshal.GetLastWin32Error());

        _hwnd = CreateWindowExW(0, ClassName, title, WS_OVERLAPPEDWINDOW | WS_VISIBLE,
            CW_USEDEFAULT, CW_USEDEFAULT, 800, 600, IntPtr.Zero, IntPtr.Zero, instance, IntPtr.Zero);
        if (_hwnd == IntPtr.Zero)
            throw new InvalidOperationException("CreateWindowEx failed: " + Marshal.GetLastWin32Error());

        ShowWindow(_hwnd, SW_SHOW);
        SetForegroundWindow(_hwnd);

        // Raw mouse input: movement counts and buttons, independent of the cursor position.
        var device = new[] { new RAWINPUTDEVICE { usUsagePage = 0x01, usUsage = 0x02, dwFlags = 0, hwndTarget = _hwnd } };
        RegisterRawInputDevices(device, 1, (uint)Marshal.SizeOf<RAWINPUTDEVICE>());
    }

    /// <summary>Hides the cursor and keeps it inside the window (missions), or gives it back.</summary>
    public void SetMouseCaptured(bool captured)
    {
        if (captured) ClipToWindow();
        if (captured == MouseCaptured) return;
        MouseCaptured = captured;
        if (captured)
        {
            while (ShowCursor(false) >= 0) { }
        }
        else
        {
            ClipCursorNone(IntPtr.Zero);
            while (ShowCursor(true) < 0) { }
        }
    }

    private void ClipToWindow()
    {
        if (!GetClientRect(_hwnd, out var client)) return;
        var topLeft = new POINT { X = client.Left, Y = client.Top };
        var bottomRight = new POINT { X = client.Right, Y = client.Bottom };
        ClientToScreen(_hwnd, ref topLeft);
        ClientToScreen(_hwnd, ref bottomRight);
        var rect = new RECT { Left = topLeft.X, Top = topLeft.Y, Right = bottomRight.X, Bottom = bottomRight.Y };
        ClipCursor(ref rect);
    }

    private void ReadRawInput(IntPtr handle)
    {
        var headerSize = (uint)Marshal.SizeOf<RAWINPUTHEADER>();
        var size = (uint)_rawBuffer.Length;
        if (GetRawInputData(handle, RID_INPUT, _rawBuffer, ref size, headerSize) == unchecked((uint)-1)) return;
        if (BitConverter.ToUInt32(_rawBuffer, 0) != RIM_TYPEMOUSE) return;

        // RAWMOUSE follows the header: usFlags, (pad), usButtonFlags, usButtonData, ulRawButtons, lLastX, lLastY.
        var m = (int)headerSize;
        var flags = BitConverter.ToUInt16(_rawBuffer, m);
        var buttons = BitConverter.ToUInt16(_rawBuffer, m + 4);
        var buttonData = BitConverter.ToInt16(_rawBuffer, m + 6);
        var x = BitConverter.ToInt32(_rawBuffer, m + 12);
        var y = BitConverter.ToInt32(_rawBuffer, m + 16);

        if ((flags & MOUSE_MOVE_ABSOLUTE) != 0)
        {
            // Remote desktop and some tablets report positions (0-65535): turn them into counts.
            if (_lastAbsX >= 0)
            {
                var width = Math.Max(800, GetSystemMetrics(0));
                var height = Math.Max(600, GetSystemMetrics(1));
                var dx = (x - _lastAbsX) * width / 65535;
                var dy = (y - _lastAbsY) * height / 65535;
                if (dx != 0 || dy != 0) MouseMoved?.Invoke(dx, dy);
            }
            _lastAbsX = x;
            _lastAbsY = y;
        }
        else if (x != 0 || y != 0)
        {
            MouseMoved?.Invoke(x, y);
        }

        if (buttons == 0) return;
        void Button(ushort down, ushort up, int index)
        {
            if ((buttons & down) != 0) MouseButton?.Invoke(index, true);
            if ((buttons & up) != 0) MouseButton?.Invoke(index, false);
        }
        Button(RI_MOUSE_LEFT_DOWN, RI_MOUSE_LEFT_UP, 0);
        Button(RI_MOUSE_RIGHT_DOWN, RI_MOUSE_RIGHT_UP, 1);
        Button(RI_MOUSE_MIDDLE_DOWN, RI_MOUSE_MIDDLE_UP, 2);
        Button(RI_MOUSE_BUTTON_4_DOWN, RI_MOUSE_BUTTON_4_UP, 3);
        Button(RI_MOUSE_BUTTON_5_DOWN, RI_MOUSE_BUTTON_5_UP, 4);
        if ((buttons & RI_MOUSE_WHEEL) != 0 && buttonData != 0) MouseWheel?.Invoke(buttonData);
    }

    public void SetTitle(string title) => SetWindowTextW(_hwnd, title);

    public void PumpMessages()
    {
        while (PeekMessageW(out var msg, IntPtr.Zero, 0, 0, PM_REMOVE))
        {
            if (msg.message == WM_QUIT) { IsOpen = false; return; }
            // No TranslateMessage while playing: the game needs no WM_CHAR, and without it NVDA's
            // "speak typed characters" does not echo game keys. Text fields turn it on.
            if (TextMode) TranslateMessage(ref msg);
            DispatchMessageW(ref msg);
        }
    }

    public void Close()
    {
        if (IsOpen) DestroyWindow(_hwnd);
    }

    private IntPtr WindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        switch (msg)
        {
            case WM_KEYDOWN:
            case WM_SYSKEYDOWN:
            {
                var vk = (int)wParam;
                var repeat = (lParam.ToInt64() & 0x40000000) != 0;
                KeyDown?.Invoke(vk, repeat);
                // Let Alt+F4 close the window; swallow other Alt combinations (no menu beep).
                if (msg == WM_SYSKEYDOWN && vk == 0x73) break;
                return IntPtr.Zero;
            }
            case WM_KEYUP:
            case WM_SYSKEYUP:
                KeyUp?.Invoke((int)wParam);
                return IntPtr.Zero;
            case 0x0102: // WM_CHAR
                if (TextMode && (int)wParam is >= 0x20 and < 0xFFFF and not 0x7F) CharTyped?.Invoke((char)(int)wParam);
                return IntPtr.Zero;
            case WM_SYSCOMMAND when ((int)wParam & 0xFFF0) == SC_KEYMENU:
                return IntPtr.Zero;
            case WM_INPUT:
                ReadRawInput(lParam);
                break; // DefWindowProc must still see it
            case WM_KILLFOCUS:
                Focused = false;
                SetMouseCaptured(false);
                FocusLost?.Invoke();
                break;
            case WM_SETFOCUS:
                Focused = true;
                FocusGained?.Invoke();
                break;
            case WM_CLOSE:
                DestroyWindow(hWnd);
                return IntPtr.Zero;
            case WM_DESTROY:
                IsOpen = false;
                PostQuitMessage(0);
                return IntPtr.Zero;
        }
        return DefWindowProcW(hWnd, msg, wParam, lParam);
    }

    public void Dispose()
    {
        SetMouseCaptured(false);
        Close();
    }
}
