using System.Reflection;
using System.Runtime.InteropServices;

namespace SilentCity.Game;

/// <summary>Finds native DLLs next to the exe (or in lib\) under their usual file names.</summary>
internal static class NativeResolver
{
    public static void Register()
    {
        NativeLibrary.SetDllImportResolver(Assembly.GetExecutingAssembly(), Resolve);
    }

    private static IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? path)
    {
        string[] candidates = name switch
        {
            OpenAL.Lib => new[] { "soft_oal.dll", "OpenAL32.dll" },
            Nvda.Lib => new[] { "nvdaControllerClient.dll", "nvdaControllerClient64.dll" },
            _ => Array.Empty<string>(),
        };
        foreach (var file in candidates)
        {
            foreach (var dir in new[] { AppContext.BaseDirectory, Path.Combine(AppContext.BaseDirectory, "lib") })
            {
                if (NativeLibrary.TryLoad(Path.Combine(dir, file), out var handle)) return handle;
            }
            if (NativeLibrary.TryLoad(file, assembly, path, out var systemHandle)) return systemHandle;
        }
        return IntPtr.Zero;
    }
}

/// <summary>Minimal OpenAL 1.1 + OpenAL Soft HRTF binding.</summary>
internal static class OpenAL
{
    public const string Lib = "openal";

    public const int AL_NONE = 0;
    public const int AL_SOURCE_RELATIVE = 0x202;
    public const int AL_PITCH = 0x1003;
    public const int AL_POSITION = 0x1004;
    public const int AL_LOOPING = 0x1007;
    public const int AL_BUFFER = 0x1009;
    public const int AL_GAIN = 0x100A;
    public const int AL_ORIENTATION = 0x100F;
    public const int AL_SOURCE_STATE = 0x1010;
    public const int AL_PLAYING = 0x1012;
    public const int AL_REFERENCE_DISTANCE = 0x1020;
    public const int AL_ROLLOFF_FACTOR = 0x1021;
    public const int AL_MAX_DISTANCE = 0x1023;
    public const int AL_FORMAT_MONO16 = 0x1101;
    public const int AL_INVERSE_DISTANCE_CLAMPED = 0xD002;

    public const int ALC_HRTF_SOFT = 0x1992;
    public const int ALC_HRTF_STATUS_SOFT = 0x1993;
    public const int ALC_TRUE = 1;

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr alcOpenDevice([MarshalAs(UnmanagedType.LPStr)] string? deviceName);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr alcCreateContext(IntPtr device, int[] attributes);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern byte alcMakeContextCurrent(IntPtr context);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alcDestroyContext(IntPtr context);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern byte alcCloseDevice(IntPtr device);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alcGetIntegerv(IntPtr device, int param, int size, int[] values);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern int alGetError();

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alDistanceModel(int model);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alGenBuffers(int n, uint[] buffers);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alDeleteBuffers(int n, uint[] buffers);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alBufferData(uint buffer, int format, short[] data, int sizeBytes, int frequency);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alGenSources(int n, uint[] sources);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alDeleteSources(int n, uint[] sources);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alSourcei(uint source, int param, int value);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alSourcef(uint source, int param, float value);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alSource3f(uint source, int param, float x, float y, float z);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alGetSourcei(uint source, int param, out int value);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alSourcePlay(uint source);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alSourceStop(uint source);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alListener3f(int param, float x, float y, float z);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alListenerfv(int param, float[] values);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alListenerf(int param, float value);

    // Streaming (voice chat playback)
    public const int AL_BUFFERS_QUEUED = 0x1015;
    public const int AL_BUFFERS_PROCESSED = 0x1016;

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alSourceQueueBuffers(uint source, int n, uint[] buffers);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alSourceUnqueueBuffers(uint source, int n, uint[] buffers);

    // Effects (EFX): reverb for tunnels and halls
    public const int AL_EFFECT_TYPE = 0x8001;
    public const int AL_EFFECT_REVERB = 0x0001;
    public const int AL_REVERB_DENSITY = 0x0001;
    public const int AL_REVERB_DIFFUSION = 0x0002;
    public const int AL_REVERB_GAIN = 0x0003;
    public const int AL_REVERB_GAINHF = 0x0004;
    public const int AL_REVERB_DECAY_TIME = 0x0005;
    public const int AL_REVERB_DECAY_HFRATIO = 0x0006;
    public const int AL_REVERB_REFLECTIONS_GAIN = 0x0007;
    public const int AL_REVERB_REFLECTIONS_DELAY = 0x0008;
    public const int AL_REVERB_LATE_REVERB_GAIN = 0x0009;
    public const int AL_REVERB_LATE_REVERB_DELAY = 0x000A;
    public const int AL_EFFECTSLOT_EFFECT = 0x0001;
    public const int AL_EFFECTSLOT_GAIN = 0x0002;
    public const int AL_AUXILIARY_SEND_FILTER = 0x20006;
    public const int AL_FILTER_NULL = 0;

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern byte alcIsExtensionPresent(IntPtr device, [MarshalAs(UnmanagedType.LPStr)] string name);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alGenEffects(int n, uint[] effects);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alDeleteEffects(int n, uint[] effects);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alEffecti(uint effect, int param, int value);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alEffectf(uint effect, int param, float value);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alGenAuxiliaryEffectSlots(int n, uint[] slots);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alDeleteAuxiliaryEffectSlots(int n, uint[] slots);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alAuxiliaryEffectSloti(uint slot, int param, int value);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alAuxiliaryEffectSlotf(uint slot, int param, float value);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alSource3i(uint source, int param, int v1, int v2, int v3);

    // Capture (voice chat microphone)
    public const int ALC_CAPTURE_SAMPLES = 0x312;

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr alcCaptureOpenDevice([MarshalAs(UnmanagedType.LPStr)] string? deviceName, uint frequency, int format, int bufferSize);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern byte alcCaptureCloseDevice(IntPtr device);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alcCaptureStart(IntPtr device);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alcCaptureStop(IntPtr device);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern void alcCaptureSamples(IntPtr device, short[] buffer, int samples);
}

/// <summary>NVDA Controller Client (ships with NVDA's developer kit / extras).</summary>
internal static class Nvda
{
    public const string Lib = "nvdacontroller";

    [DllImport(Lib, CharSet = CharSet.Unicode)]
    public static extern int nvdaController_testIfRunning();

    [DllImport(Lib, CharSet = CharSet.Unicode)]
    public static extern int nvdaController_speakText(string text);

    [DllImport(Lib, CharSet = CharSet.Unicode)]
    public static extern int nvdaController_cancelSpeech();
}

/// <summary>Just enough Win32 for one keyboard-focused window.</summary>
internal static class User32
{
    public const uint WS_OVERLAPPEDWINDOW = 0x00CF0000;
    public const uint WS_VISIBLE = 0x10000000;
    public const int CW_USEDEFAULT = unchecked((int)0x80000000);
    public const int SW_SHOW = 5;
    public const uint PM_REMOVE = 0x0001;

    public const uint WM_DESTROY = 0x0002;
    public const uint WM_SETFOCUS = 0x0007;
    public const uint WM_KILLFOCUS = 0x0008;
    public const uint WM_CLOSE = 0x0010;
    public const uint WM_QUIT = 0x0012;
    public const uint WM_KEYDOWN = 0x0100;
    public const uint WM_KEYUP = 0x0101;
    public const uint WM_SYSKEYDOWN = 0x0104;
    public const uint WM_SYSKEYUP = 0x0105;
    public const uint WM_SYSCOMMAND = 0x0112;
    public const int SC_KEYMENU = 0xF100;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct WNDCLASSEX
    {
        public uint cbSize;
        public uint style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public int ptX;
        public int ptY;
        public uint lPrivate;
    }

    public delegate IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern ushort RegisterClassExW(ref WNDCLASSEX wc);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr CreateWindowExW(uint exStyle, string className, string windowName, uint style,
        int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int cmdShow);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool DestroyWindow(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern bool SetWindowTextW(IntPtr hWnd, string text);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr DefWindowProcW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern bool PeekMessageW(out MSG msg, IntPtr hWnd, uint min, uint max, uint remove);

    [DllImport("user32.dll")]
    public static extern bool TranslateMessage(ref MSG msg);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr DispatchMessageW(ref MSG msg);

    [DllImport("user32.dll")]
    public static extern void PostQuitMessage(int exitCode);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr LoadCursorW(IntPtr instance, IntPtr cursorName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

    [DllImport("gdi32.dll")]
    public static extern IntPtr GetStockObject(int obj);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr GetModuleHandleW(string? moduleName);

    // ---------------------------------------------------------------- mouse (Raw Input)

    public const uint WM_INPUT = 0x00FF;
    public const uint RID_INPUT = 0x10000003;
    public const uint RIM_TYPEMOUSE = 0;
    public const ushort MOUSE_MOVE_ABSOLUTE = 0x01;
    public const ushort RI_MOUSE_LEFT_DOWN = 0x0001, RI_MOUSE_LEFT_UP = 0x0002,
        RI_MOUSE_RIGHT_DOWN = 0x0004, RI_MOUSE_RIGHT_UP = 0x0008,
        RI_MOUSE_MIDDLE_DOWN = 0x0010, RI_MOUSE_MIDDLE_UP = 0x0020,
        RI_MOUSE_BUTTON_4_DOWN = 0x0040, RI_MOUSE_BUTTON_4_UP = 0x0080,
        RI_MOUSE_BUTTON_5_DOWN = 0x0100, RI_MOUSE_BUTTON_5_UP = 0x0200,
        RI_MOUSE_WHEEL = 0x0400;

    [StructLayout(LayoutKind.Sequential)]
    public struct RAWINPUTDEVICE
    {
        public ushort usUsagePage;
        public ushort usUsage;
        public uint dwFlags;
        public IntPtr hwndTarget;
    }

    /// <summary>Only used for its size (24 bytes on 64-bit Windows).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct RAWINPUTHEADER
    {
        public uint dwType;
        public uint dwSize;
        public IntPtr hDevice;
        public IntPtr wParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X, Y;
    }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] devices, uint count, uint size);

    [DllImport("user32.dll")]
    public static extern uint GetRawInputData(IntPtr rawInput, uint command, byte[]? data, ref uint size, uint headerSize);

    [DllImport("user32.dll")]
    public static extern bool ClipCursor(ref RECT rect);

    [DllImport("user32.dll", EntryPoint = "ClipCursor")]
    public static extern bool ClipCursorNone(IntPtr rect);

    [DllImport("user32.dll")]
    public static extern int ShowCursor(bool show);

    [DllImport("user32.dll")]
    public static extern bool GetClientRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    public static extern bool ClientToScreen(IntPtr hWnd, ref POINT point);

    [DllImport("user32.dll")]
    public static extern int GetSystemMetrics(int index);

    [DllImport("winmm.dll")]
    public static extern uint timeBeginPeriod(uint ms);

    [DllImport("winmm.dll")]
    public static extern uint timeEndPeriod(uint ms);
}
