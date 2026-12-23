using Avalonia;

namespace ZouzhiPaws;

// Static ANSI keycap artwork. Labels describe the layout, never the user's text.
// The OS callback projects directly onto one drawing rectangle.
internal static class Keybed
{
    private static readonly string[] Names = ("Esc F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12 "+
        "反引号 1 2 3 4 5 6 7 8 9 0 - = 退格 "+
        "Tab Q W E R T Y U I O P [ ] 反斜线 "+
        "大写锁定 A S D F G H J K L ; 引号 回车 "+
        "左Shift Z X C V B N M , . / 右Shift "+
        (OperatingSystem.IsMacOS() ? "左Ctrl 左Option 左Command 空格 右Command 右Option 菜单 右Ctrl " :
        "左Ctrl 左Win 左Alt 空格 右Alt 右Win 菜单 右Ctrl ")+
        "截屏 滚动锁定 Pause Insert Home PageUp Delete End PageDown ↑ ← ↓ → "+
        "数字锁定 小键盘/ 小键盘* 小键盘- 小键盘7 小键盘8 小键盘9 小键盘4 小键盘5 小键盘6 "+
        "小键盘1 小键盘2 小键盘3 小键盘+ 小键盘回车 小键盘0 小键盘.").Split(' ');
    internal readonly record struct Cap(Rect Bounds, int Tint, string Name, string Legend);

    private static string LegendFor(string name) => name switch
    {
        "退格" => "←", "反引号" => "\u0060", "反斜线" => "\\", "大写锁定" => "Caps",
        "引号" => "'", "回车" => "Enter", "空格" => "SPACE", "菜单" => "≡",
        "左Shift" or "右Shift" => "Shift", "左Ctrl" or "右Ctrl" => "Ctrl",
        "左Win" or "右Win" => "Win", "左Alt" or "右Alt" => "Alt",
        "左Option" or "右Option" => "Opt", "左Command" or "右Command" => "Cmd",
        "截屏" => "Prt", "滚动锁定" => "Sl", "Pause" => "Ⅱ",
        "Insert" => "Ins", "Home" => "H", "PageUp" => "P↑",
        "Delete" => "Del", "PageDown" => "P↓", "数字锁定" => "N",
        "小键盘回车" => "↵",
        _ when name.StartsWith("小键盘", StringComparison.Ordinal) => name[3..],
        _ => name
    };
    private static readonly Dictionary<int, Rect> windows = new(), mac = new();
    internal static readonly Cap[] Caps;

    static Keybed()
    {
        var caps = new List<Cap>();
        void Place(int position, double x, int row, double width = 1, int apple = -1, int height = 1, int tint = 0)
        {
            var bounds = new Rect(19 + x * 9.8, 120 + row * 9.6,
                width * 9.8 - 1.45, height * 9.6 - 2);
            windows.Add(position, bounds);
            if (apple >= 0) mac.Add(apple, bounds);
            var name = Names[caps.Count];
            caps.Add(new(bounds, tint, name, LegendFor(name)));
        }
        void Line(int start, double x, int row, int[] apple)
        {
            for (int i = 0; i < apple.Length; i++) Place(start + i, x + i, row, 1, apple[i]);
        }
        Place(1, 0, 0, 1, 53, tint: 2);
        Line(59, 2, 0, [122, 120, 99, 118]);
        Line(63, 6.5, 0, [96, 97, 98, 100]);
        Line(67, 11, 0, [101, 109]);
        Line(87, 13, 0, [103, 111]);
        Place(41, 0, 1, 1, 50);
        Line(2, 1, 1, [18, 19, 20, 21, 23, 22, 26, 28, 25, 29, 27, 24]);
        Place(14, 13, 1, 2, 51, tint: 1);
        Place(15, 0, 2, 1.5, 48, tint: 1);
        Line(16, 1.5, 2, [12, 13, 14, 15, 17, 16, 32, 34, 31, 35, 33, 30]);
        Place(43, 13.5, 2, 1.5, 42);
        Place(58, 0, 3, 1.75, 57, tint: 1);
        Line(30, 1.75, 3, [0, 1, 2, 3, 5, 4, 38, 40, 37, 41, 39]);
        Place(28, 12.75, 3, 2.25, 36, tint: 2);
        Place(42, 0, 4, 2.25, 56, tint: 1);
        Line(44, 2.25, 4, [6, 7, 8, 9, 11, 45, 46, 43, 47, 44]);
        Place(54, 12.25, 4, 2.75, 60, tint: 1);
        Place(29, 0, 5, 1.25, 59);
        Place(0x15b, 1.25, 5, 1.25, 58);
        Place(56, 2.5, 5, 1.25, 55);
        Place(57, 3.75, 5, 6.25, 49, tint: 1);
        Place(0x138, 10, 5, 1.25, 54);
        Place(0x15c, 11.25, 5, 1.25, 61);
        Place(0x15d, 12.5, 5, 1.25);
        Place(0x11d, 13.75, 5, 1.25, 62);

        const double nav = 15.4, pad = 18.8;
        Place(0x137, nav, 0, 1, 105);
        Place(70, nav + 1, 0, 1, 107);
        Place(69, nav + 2, 0, 1, 113);
        Place(0x152, nav, 1, 1, 114);
        Place(0x147, nav + 1, 1, 1, 115);
        Place(0x149, nav + 2, 1, 1, 116);
        Place(0x153, nav, 2, 1, 117);
        Place(0x14f, nav + 1, 2, 1, 119);
        Place(0x151, nav + 2, 2, 1, 121);
        Place(0x148, nav + 1, 4, 1, 126, tint: 1);
        Place(0x14b, nav, 5, 1, 123, tint: 1);
        Place(0x150, nav + 1, 5, 1, 125, tint: 1);
        Place(0x14d, nav + 2, 5, 1, 124, tint: 1);
        Place(0x145, pad, 1, 1, 71);
        Place(0x135, pad + 1, 1, 1, 75);
        Place(55, pad + 2, 1, 1, 67);
        Place(74, pad + 3, 1, 1, 78);
        Line(71, pad, 2, [89, 91, 92]);
        Line(75, pad, 3, [86, 87, 88]);
        Line(79, pad, 4, [83, 84, 85]);
        Place(78, pad + 3, 2, 1, 69, 2, 1);
        Place(0x11c, pad + 3, 4, 1, 76, 2, 2);
        Place(82, pad, 5, 2, 82);
        Place(83, pad + 2, 5, 1, 65);
        Caps = caps.ToArray();
    }

    internal static Rect Windows(int position, bool extended = false)
    {
        // Windows can report right shift with the extended flag.
        if (position == 54) extended = false;
        return windows.GetValueOrDefault(position | (extended ? 256 : 0));
    }
    internal static Rect Mac(long position) => mac.GetValueOrDefault((int)position);
}
