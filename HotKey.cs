using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace TodoApp;

public sealed partial class HotKey : IDisposable
{
    public const string Name = "Ctrl+Alt+N";
    private const int Id = 0x4E01;
    private const int HotKeyMessage = 0x0312;
    private const uint ControlAltNoRepeat = 0x4003;
    private const uint LetterN = 0x4E;

    private readonly HwndSource _source;
    private readonly Action _pressed;

    public HotKey(Window window, Action pressed)
    {
        _pressed = pressed;
        _source = HwndSource.FromHwnd(new WindowInteropHelper(window).EnsureHandle())!;
        _source.AddHook(OnMessage);
        IsRegistered = RegisterHotKey(_source.Handle, Id, ControlAltNoRepeat, LetterN);
    }

    public bool IsRegistered { get; }

    public void Dispose()
    {
        if (IsRegistered)
            UnregisterHotKey(_source.Handle, Id);
        _source.RemoveHook(OnMessage);
    }

    private IntPtr OnMessage(IntPtr window, int message, IntPtr id, IntPtr data, ref bool handled)
    {
        if (message == HotKeyMessage && id == Id)
        {
            handled = true;
            _pressed();
        }
        return IntPtr.Zero;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UnregisterHotKey(IntPtr window, int id);
}
