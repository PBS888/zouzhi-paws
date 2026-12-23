using System.Runtime.InteropServices;
using Avalonia.Threading;
namespace ZouzhiPaws;

// No key state arrays, string conversion, event histories or observers outside this module.
internal sealed class Pulse(Action<Beat> show, Action<Avalonia.Rect>? light = null) : IDisposable
{
    readonly WinProc callback = WinInput;
    readonly MacProc tap = MacInput;
    static Pulse? live;
    nint handle, source, loop;
    volatile bool enabled;
    int pending;
    public bool Open()
    {
        live = this;
        if (OperatingSystem.IsWindows()) handle = SetWindowsHookExW(13, callback, GetModuleHandleW(0), 0);
        else if (OperatingSystem.IsMacOS())
        {
            handle = CGEventTapCreate(1, 0, 1, (1ul << 10) | (1ul << 11), tap, 0);
            if (handle != 0)
            {
                loop = CFRunLoopGetMain();
                source = CFMachPortCreateRunLoopSource(0, handle, 0);
                CFRunLoopAddSource(loop, source, CommonModes);
            }
        }
        return enabled = handle != 0;
    }
    public void Dispose()
    {
        enabled = false;
        if (live == this) live = null;
        if (handle == 0) return;
        if (OperatingSystem.IsWindows()) UnhookWindowsHookEx(handle);
        else
        {
            CFRunLoopRemoveSource(loop, source, CommonModes);
            CFMachPortInvalidate(handle); CFRelease(source); CFRelease(handle);
        }
        handle = 0;
    }
    internal static Zone Scan(int scan) => scan switch
    {
        57 => Zone.Space,
        >= 2 and <= 6 or >= 16 and <= 20 or >= 30 and <= 34 or >= 44 and <= 48 => Zone.Left,
        >= 7 and <= 13 or >= 21 and <= 27 or >= 35 and <= 41 or >= 49 and <= 53 => Zone.Right,
        _ => Zone.Enter
    };
    internal static Zone MacZone(long slot) => slot switch
    {
        49 => Zone.Space,
        0 or 1 or 2 or 3 or 5 or 6 or 7 or 8 or 9 or 11 or 12 or 13 or 14 or 15 or 17 or 18 or 19 or 20 or 21 or 23 => Zone.Left,
        4 or 16 or 22 or >= 24 and <= 35 or >= 37 and <= 47 or 50 => Zone.Right,
        _ => Zone.Enter
    };
    static nint WinInput(int status, nint message, nint data)
    {
        if (status >= 0 && live is { enabled: true } sink && (Marshal.ReadInt32(data, 8) & 0x12) == 0)
        {
            var position = Marshal.ReadInt32(data, 4);
            var beat = new Beat(Scan(position), message is 256 or 260);
            sink.Check(beat, beat.Down ? Keybed.Windows(position, (Marshal.ReadInt32(data, 8) & 1) != 0) : default);
        }
        return CallNextHookEx(0, status, message, data);
    }
    // Query only the secure-control flag on a worker. No COM or blocking in the hook.
    void Check(Beat beat, Avalonia.Rect cap)
    {
        if (Interlocked.Increment(ref pending) > 6) { Interlocked.Decrement(ref pending); return; }
        var foreground = GetForegroundWindow();
        var started = Environment.TickCount64;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                if (enabled && foreground != 0 && OperatingSystem.IsWindows() && SafeFocus.Allowed())
                    Dispatcher.UIThread.Post(() =>
                    {
                        if (enabled && Environment.TickCount64 - started < 120 && foreground == GetForegroundWindow() && !Platform.Blocked())
                            Emit(beat, cap, started);
                    });
            }
            finally { Interlocked.Decrement(ref pending); }
        });
    }
    long latest;
    void Emit(Beat beat, Avalonia.Rect cap, long started)
    {
        if (beat.Down)
        {
            // Count a delayed beat, but never relight an older key.
            bool current = started >= latest;
            if (current) latest = started;
            light?.Invoke(current ? cap : default);
        }
        show(beat);
    }
    static nint MacInput(nint proxy, uint kind, nint ev, nint context)
    {
        if (live is { enabled: true } sink && kind is 10 or 11 && !IsSecureEventInputEnabled()
            && CGEventGetIntegerValueField(ev, 8) == 0)
        {
            var position = CGEventGetIntegerValueField(ev, 9);
            sink.Emit(new Beat(MacZone(position), kind == 10), kind == 10 ? Keybed.Mac(position) : default, Environment.TickCount64);
        }
        return ev;
    }
    delegate nint WinProc(int code, nint msg, nint p);
    delegate nint MacProc(nint proxy, uint type, nint ev, nint ctx);
    [DllImport("user32")] static extern nint SetWindowsHookExW(int id, WinProc cb, nint module, uint thread);
    [DllImport("user32")] static extern bool UnhookWindowsHookEx(nint h);
    [DllImport("user32")] static extern nint CallNextHookEx(nint h, int code, nint msg, nint ptr);
    [DllImport("kernel32")] static extern nint GetModuleHandleW(nint p);
    [DllImport("user32")] internal static extern nint GetForegroundWindow();
    const string CG = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics", CF = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    static nint CommonModes => Modes.Value;
    static readonly Lazy<nint> Modes = new(() => Marshal.ReadIntPtr(NativeLibrary.GetExport(NativeLibrary.Load(CF), "kCFRunLoopCommonModes")));
    [DllImport(CG)] static extern nint CGEventTapCreate(int tap, int place, int options, ulong mask, MacProc callback, nint ctx);
    [DllImport(CG)] static extern long CGEventGetIntegerValueField(nint ev, int field);
    [DllImport(CF)] static extern nint CFRunLoopGetMain();
    [DllImport(CF)] static extern nint CFMachPortCreateRunLoopSource(nint a, nint port, nint order);
    [DllImport(CF)] static extern void CFRunLoopAddSource(nint loop, nint src, nint mode);
    [DllImport(CF)] static extern void CFRunLoopRemoveSource(nint loop, nint src, nint mode);
    [DllImport(CF)] static extern void CFMachPortInvalidate(nint h);
    [DllImport(CF)] static extern void CFRelease(nint h);
    [DllImport("/System/Library/Frameworks/Carbon.framework/Carbon")]
    [return: MarshalAs(UnmanagedType.I1)] internal static extern bool IsSecureEventInputEnabled();
}

[System.Runtime.Versioning.SupportedOSPlatform("windows")]
internal static class SafeFocus
{
    [ThreadStatic] static IAutomation? automation;
    [ComImport, Guid("30CBE57D-D9D0-452A-AB13-7AC5AC4825EE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAutomation
    {
        void Compare(); void CompareIds(); void Root(); void Handle(nint hwnd, out IElement element); void Point();
        void GetFocusedElement(out IElement element);
    }
    [ComImport, Guid("D22108AA-8AC5-49A5-837B-37BBB3D7591E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IElement
    {
        void Focus(); void Id(); void First(); void All(); void FirstCached(); void AllCached(); void Updated();
        void Current(); void GetCurrentPropertyValueEx(int id, int noDefault, [MarshalAs(UnmanagedType.Struct)] out object result);
    }
    internal static bool Allowed(nint forTest = 0)
    {
        try
        {
            automation ??= (IAutomation)Activator.CreateInstance(Type.GetTypeFromCLSID(new("FF48DBA4-60EF-4201-AA87-54103EEF594E"), true)!)!;
            IElement element;
            if (forTest == 0) automation.GetFocusedElement(out element);
            else automation.Handle(forTest, out element);
            if (element == null) return false;
            try { element.GetCurrentPropertyValueEx(30019, 1, out var secure); return secure is false; }
            finally { Marshal.ReleaseComObject(element); }
        }
        catch (Exception) { automation = null; return false; }
    }
}
