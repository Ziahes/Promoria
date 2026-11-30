using System.Runtime.InteropServices;

namespace Promoria.Services;

/// <summary>
/// A keyboard shortcut that works while other apps are in front (Windows only). It runs on its own thread,
/// which receives the key presses from Windows; <see cref="Pressed"/> is raised on that thread.
/// </summary>
public sealed class HotkeyListener : IDisposable
{
    public const uint Alt = 0x1;
    public const uint Control = 0x2;

    private const uint NoRepeat = 0x4000;
    private const uint WmHotkey = 0x312;
    private const uint WmQuit = 0x12;
    private const int Id = 1;

    private readonly TaskCompletionSource<bool> _registered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private uint _threadId;

    public event Action? Pressed;

    public HotkeyListener(uint modifiers, uint key)
    {
        new Thread(() => Run(modifiers, key)) { IsBackground = true, Name = "Promoria hotkey" }.Start();
    }

    /// <summary>False when another app already uses the shortcut.</summary>
    public Task<bool> Registered => _registered.Task;

    private void Run(uint modifiers, uint key)
    {
        _threadId = GetCurrentThreadId();
        if (!RegisterHotKey(IntPtr.Zero, Id, modifiers | NoRepeat, key))
        {
            _registered.SetResult(false);
            return;
        }

        _registered.SetResult(true);
        while (GetMessage(out var message, IntPtr.Zero, 0, 0) > 0)
        {
            if (message.Message == WmHotkey)
                Pressed?.Invoke();
        }

        UnregisterHotKey(IntPtr.Zero, Id);
    }

    public void Dispose()
    {
        if (_threadId != 0)
            PostThreadMessage(_threadId, WmQuit, IntPtr.Zero, IntPtr.Zero);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Msg
    {
        public IntPtr Handle;
        public uint Message;
        public IntPtr WParam;
        public IntPtr LParam;
        public uint Time;
        public int X;
        public int Y;
        public uint Private;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr handle, int id, uint modifiers, uint key);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr handle, int id);

    [DllImport("user32.dll")]
    private static extern int GetMessage(out Msg message, IntPtr handle, uint filterMin, uint filterMax);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostThreadMessage(uint threadId, uint message, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();
}
