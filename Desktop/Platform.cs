using Avalonia;
using Avalonia.Controls;
using System.Runtime.InteropServices;
namespace ZouzhiPaws;

internal static class Platform
{
    [DllImport("user32")] static extern nint OpenInputDesktop(uint flags, bool inherit, uint access);
    [DllImport("user32")] static extern bool CloseDesktop(nint desktop);
    [DllImport("user32")] static extern bool GetCursorPos(out PixelPoint pos);
    [DllImport("user32", EntryPoint = "GetWindowLongPtrW")] static extern nint Style(nint window, int index);
    [DllImport("user32", EntryPoint = "SetWindowLongPtrW")] static extern nint SetStyle(nint window, int index, nint value);
    const string Obj = "/usr/lib/libobjc.A.dylib";
    [DllImport(Obj)] static extern nint sel_registerName(string name);
    [DllImport(Obj, EntryPoint = "objc_msgSend")] static extern void Mouse(nint target, nint selector, byte ignore);
    [StructLayout(LayoutKind.Sequential)] struct NSPoint { public double X, Y; }
    [DllImport(Obj, EntryPoint = "objc_msgSend")] static extern NSPoint Position(nint target, nint selector);
    [DllImport("wtsapi32")] static extern bool WTSRegisterSessionNotification(nint h, int flags);
    [DllImport("wtsapi32", EntryPoint = "WTSUnRegisterSessionNotification")] internal static extern bool Unregister(nint h);
    internal static void Register(nint h)
    {
        WTSRegisterSessionNotification(h, 0);
        SetStyle(h, -20, Style(h, -20) | 0x08000000);
    }
    const string CF = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")] static extern nint CGSessionCopyCurrentDictionary();
    [DllImport(CF)] static extern nint CFStringCreateWithCString(nint a, string key, int encoding);
    [DllImport(CF)] static extern nint CFDictionaryGetValue(nint d, nint key);
    [DllImport(CF)] static extern byte CFBooleanGetValue(nint b);
    [DllImport(CF)] static extern void CFRelease(nint h);
    static bool Flag(nint dict, string name)
    {
        var key = CFStringCreateWithCString(0, name, 0x08000100);
        try { var v = CFDictionaryGetValue(dict, key); return v != 0 && CFBooleanGetValue(v) != 0; }
        finally { CFRelease(key); }
    }
    internal static bool Blocked()
    {
        if (OperatingSystem.IsWindows())
        {
            var desk = OpenInputDesktop(0, false, 0x100); if (desk == 0) return true; CloseDesktop(desk); return false;
        }
        if (!OperatingSystem.IsMacOS() || Pulse.IsSecureEventInputEnabled()) return true;
        var d = CGSessionCopyCurrentDictionary();
        if (d == 0) return true;
        try { return Flag(d, "CGSSessionScreenIsLocked") || !Flag(d, "kCGSessionOnConsoleKey"); }
        finally { CFRelease(d); }
    }
    internal static void Hit(Window w, nint h, bool locked)
    {
        if (h == 0 || !w.IsVisible || w.Content is not Portrait portrait) return;
        if (OperatingSystem.IsWindows())
        {
            GetCursorPos(out var pt);
            var pos = w.PointToClient(pt);
            // Outside the HWND the OS already ignores us. Keep it ready for a fast click.
            var inside = pos.X >= 0 && pos.Y >= 0 && pos.X < w.Width && pos.Y < w.Height;
            var ignore = locked || (inside && !portrait.HitAt(pos.X * 260 / w.Width, pos.Y * 192 / w.Height));
            var current = Style(h, -20); var next = ignore ? current | 0x20 : current & ~0x20;
            if (next != current) SetStyle(h, -20, next);
        }
        if (OperatingSystem.IsMacOS())
        {
            var pt = Position(h, sel_registerName("mouseLocationOutsideOfEventStream"));
            var ignore = locked || !portrait.HitAt(pt.X * 260 / w.Width, 192 - pt.Y * 192 / w.Height);
            Mouse(h, sel_registerName("setIgnoresMouseEvents:"), (byte)(ignore ? 1 : 0));
        }
    }
}
