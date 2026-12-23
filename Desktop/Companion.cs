using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using System.Text.Json;
using System.Runtime.InteropServices;

namespace ZouzhiPaws;

internal sealed partial class Options
{
    public string Pet { get; set; } = "";
    public int Scale { get; set; } = 1;
    public int Skin { get; set; }
    public int? X { get; set; }
    public int? Y { get; set; }
    public int Water { get; set; }
    public bool Locked { get; set; }
    public bool PauseFavorites { get; set; }
    public bool HideKeyLight { get; set; }
    public bool Enabled { get; set; }
}
internal sealed partial class Companion : IDisposable
{
    internal const string Notice = "仅在本地同步敲击节拍驱动动画，绝不记录、存储或上传任何输入内容";
    readonly string root;
    readonly Options settings;
    internal readonly Portrait art = new();
    internal readonly Window window;
    readonly NativeMenu menu = new();
    readonly DispatcherTimer guard = new() { Interval = TimeSpan.FromMilliseconds(250) };
    readonly NativeMenuItem toggle, pause, pass, status, hide;
    bool paused, suspended, simulated, presenting;
    readonly DispatcherTimer water = new();
    Pulse? input;
    nint hwnd;
    internal Companion(NativeMenu tray, string directory, bool test = false)
    {
        simulated = test;
        root = directory;
        try { settings = JsonSerializer.Deserialize<Options>(File.ReadAllText(Path.Combine(root, "preferences.json"))) ?? new(); }
        catch { settings = new(); }
        settings.Scale = Math.Clamp(settings.Scale, 0, 2);
        art.Skin = settings.Skin = Math.Clamp(settings.Skin, 0, 2);
        if (!Minutes.Contains(settings.Water)) settings.Water = 0;
        window = new Window
        {
            Title = "走之神兽桌宠键盘",
            Background = Brushes.Transparent,
            TransparencyLevelHint = [WindowTransparencyLevel.Transparent],
            WindowDecorations = WindowDecorations.None,
            ShowActivated = false,
            ShowInTaskbar = false,
            Topmost = true,
            CanResize = false,
            Content = art
        };
        tray.Add(new NativeMenuItem("走之神兽桌宠键盘") { Menu = menu });
        status = new NativeMenuItem("已关闭") { IsEnabled = false }; menu.Add(status);
        toggle = Add("开启桌宠…", () => { if (settings.Enabled) Disable(); else Consent(); });
        pause = Add("暂停陪伴", () => { paused = !paused; Update(); });
        pass = Add("锁定防误触", () => { settings.Locked = !settings.Locked; Update(); Save(); });
        Group("桌宠大小", Sizes, SetSize);
        Add("旅行装扮与福利口令", TravelPanel);
        Add("复位到主屏右下角", () => { settings.X = settings.Y = null; Place(); Save(); });
        var lamp = new NativeMenuItem(settings.HideKeyLight ? "开启单键亮灯" : "关闭单键亮灯");
        menu.Add(lamp);
        lamp.Click += (_, _) =>
        {
            settings.HideKeyLight = !settings.HideKeyLight;
            lamp.Header = settings.HideKeyLight ? "开启单键亮灯" : "关闭单键亮灯";
            art.Light(default);
            ShowTotals();
            Save();
        };
        hide = new NativeMenuItem("演示隐身"); menu.Add(hide);
        hide.Click += (_, _) =>
        {
            if (!settings.Enabled) return; presenting = !presenting;
            if (presenting) window.Hide(); else { window.Show(); Place(); }
            hide.Header = presenting ? "结束演示，显示桌宠" : "演示隐身"; Update();
        };
        Group("喝水提醒", WaterLabels, SetWater);
        water.Tick += (_, _) =>
        {
            if (!art.Running) return; art.Drink = true; art.InvalidateVisual();
            DispatcherTimer.RunOnce(() => { art.Drink = false; art.InvalidateVisual(); }, TimeSpan.FromSeconds(6));
        };
        window.Screens.Changed += (_, _) => { if (window.IsVisible) { CloseQuick(); Place(); } };
        Add("关于与隐私", Consent);
        art.PetName = "小橘";
        closeDelay.Tick += (_, _) => { if (quick?.IsPointerOver != true) CloseQuick(); };
        Point? press = null; Avalonia.Input.PointerPressedEventArgs? down = null;
        art.PointerPressed += (_, e) => { if (!settings.Locked && e.GetCurrentPoint(art).Properties.IsLeftButtonPressed) { press = e.GetPosition(art); down = e; } };
        art.PointerMoved += (_, e) =>
        {
            if (press is { } p && ((Vector)(e.GetPosition(art) - p)).Length > 4 && e.GetCurrentPoint(art).Properties.IsLeftButtonPressed)
            {
                press = null; CloseQuick(); window.BeginMoveDrag(down!);
            }
        };
        art.PointerReleased += (_, e) =>
        {
            var from = press;
            press = null;
            if (from is { } p && ((Vector)(e.GetPosition(art) - p)).Length <= 4)
            {
                if (OpenBubble(p)) return;
                PetClick(p.Y < art.Bounds.Height * .61);
            }
        };
        window.PositionChanged += (_, e) => { if (window.IsVisible) { settings.X = e.Point.X; settings.Y = e.Point.Y; } };
        guard.Tick += (_, _) =>
        {
            var blocked = Blocked();
            if (blocked != suspended)
            {
                suspended = blocked;
                if (!blocked) CheckCalendar(true);
                Update();
            }
            Platform.Hit(window, hwnd, settings.Locked);
        };
        if (OperatingSystem.IsWindows()) Win32Properties.AddWndProcHookCallback(window, OnMessage);
        Setup();
        window.Activated += (_, _) => CheckCalendar(true);
        if (settings.Enabled || simulated) Enable(); else Update();
    }
    internal NativeMenuItem Add(string text, Action action, NativeMenu? target = null)
    {
        var item = new NativeMenuItem(text); item.Click += (_, _) => action(); (target ?? menu).Add(item); return item;
    }
    void Group(string label, string[] titles, Action<int> choose)
    {
        var m = new NativeMenu(); menu.Add(new NativeMenuItem(label) { Menu = m });
        foreach (var i in Enumerable.Range(0, titles.Length)) Add(titles[i], () => choose(i), m);
    }
    Window? info;
    void Consent()
    {
        if (info != null) { info.Activate(); return; }
        var panel = new StackPanel { Margin = new Thickness(28), Spacing = 16 };
        info = new Window
        {
            Title = "走之 · 神兽桌宠键盘",
            Width = 408,
            SizeToContent = SizeToContent.Height,
            Background = Brush.Parse("#FFF9EF"),
            Content = panel,
            WindowStartupLocation = WindowStartupLocation.CenterScreen
        };
        panel.Children.Add(new TextBlock { Text = "让小同事陪你上班", FontSize = 23 });
        panel.Children.Add(new TextBlock { Text = PublicNotice, TextWrapping = TextWrapping.Wrap });
        var button = new Button { Content = settings.Enabled ? "知道了" : "同意并开启", Padding = new Thickness(16, 9) };
        button.Click += (_, _) => { info?.Close(); if (!settings.Enabled) Enable(); }; panel.Children.Add(button);
        info.Closed += (_, _) => info = null;
        info.Show();
    }
    void Save()
    {
        if (simulated) return;
        try
        {
            Directory.CreateDirectory(root); var p = Path.Combine(root, "preferences.json");
            File.WriteAllText(p + ".new", JsonSerializer.Serialize(settings)); File.Move(p + ".new", p, true);
        }
        catch (IOException) { status.Header = "设置暂时无法保存"; }
        catch (UnauthorizedAccessException) { status.Header = "设置目录不可写"; }
    }
    static readonly int[] Minutes = [0,30,45,60];
    static readonly string[] WaterLabels = ["关闭","30 分钟","45 分钟","60 分钟"];
    static readonly string[] Sizes = ["小","中","大"];
    static readonly string[] Skins = ["抹茶牛奶","莓果奶霜","海盐苏打"];
    void SetSize(int i)
    {
        settings.Scale = i;
        Place();
        if (quick != null) PositionQuick(quick);
        Save(); redrawOptions?.Invoke();
    }
    void SetSkin(int i)
    {
        art.Skin = settings.Skin = i;
        art.InvalidateVisual(); refreshPicker?.Invoke();
        Save(); redrawOptions?.Invoke();
    }
    void SetWater(int i)
    {
        settings.Water = Minutes[i];
        art.Drink = false; art.InvalidateVisual();
        DrinkTimer(); Save(); redrawOptions?.Invoke();
    }
    void DrinkTimer() { water.Stop(); if (settings.Enabled && settings.Water is 30 or 45 or 60) { water.Interval = TimeSpan.FromMinutes(settings.Water); water.Start(); } }
    void Enable()
    {
        CheckCalendar();
        settings.Enabled = true; paused = false; presenting = false; hide.Header = "演示隐身"; DrinkTimer();
        Place(); window.Show(); hwnd = window.TryGetPlatformHandle()?.Handle ?? 0; Place();
        if (OperatingSystem.IsWindows()) Platform.Register(hwnd); suspended = Blocked(); guard.Start(); Update(); Save(); Enabled();
    }
    void Disable()
    {
        if (OperatingSystem.IsWindows()) Platform.Unregister(hwnd); settings.Enabled = false; water.Stop(); guard.Stop(); Update(); window.Hide(); Save(); Disabled();
    }
    internal void Update()
    {
        if (!settings.Enabled || presenting || suspended || settings.Locked) CloseQuick();
        if (!settings.Enabled || presenting || suspended) picker?.Close();
        if (!settings.Enabled || presenting || suspended || paused) DismissTravel();
        var run = settings.Enabled && !paused && !suspended && !presenting;
        if (run && !simulated && input == null)
        {
            input = new Pulse(OnBeat, Flash);
            if (!input.Open()) { input.Dispose(); input = null; paused = true; run = false; status.Header = "缺少权限，请检查后恢复"; }
        }
        else if (!run) { input?.Dispose(); input = null; }
        art.Start(run);
        if (!paused || input != null || !settings.Enabled) status.Header = !settings.Enabled ? "已关闭" : presenting ? "演示中" : suspended ? "已自动静默" : "陪伴中 · 本地响应";
        else if (status.Header != "缺少权限，请检查后恢复") status.Header = "已暂停";
        toggle.Header = settings.Enabled ? "关闭桌宠" : "开启桌宠…";
        pause.Header = paused ? "恢复陪伴" : "暂停陪伴"; pause.IsEnabled = settings.Enabled;
        pass.Header = settings.Locked ? "解除锁定" : "锁定防误触";
        if (hwnd != 0) Platform.Hit(window, hwnd, settings.Locked);
    }
    internal void Place()
    {
        var scale = new[] { .70, 1, 1.3 }[settings.Scale];
        window.Width = 260 * scale; window.Height = (192 + art.TopSpace) * scale;
        var screen = window.Screens.Primary;
        if (screen == null) return;
        if (settings.X is int x && settings.Y is int y)
        {
            var previous = window.Screens.All.FirstOrDefault(s => s.WorkingArea.Contains(new PixelPoint(x, y)));
            if (previous != null) screen = previous;
            else { settings.X = null; settings.Y = null; }
        }
        window.Position = Clamp(screen.WorkingArea, screen.Scaling, window.Width, window.Height, settings.X, settings.Y);
    }
    internal static PixelPoint Clamp(PixelRect area, double dpi, double w, double h, int? x, int? y)
    {
        int right = Math.Max(area.X, area.Right - (int)Math.Ceiling(w * dpi)), bottom = Math.Max(area.Y, area.Bottom - (int)Math.Ceiling(h * dpi));
        return new PixelPoint(Math.Clamp(x ?? right - 20, area.X, right), Math.Clamp(y ?? bottom - 5, area.Y, bottom));
    }
    bool asleep, locked;
    nint OnMessage(nint handle, uint msg, nint w, nint l, ref bool handled)
    {
        if (msg == 0x84 && settings.Enabled && window.IsVisible)
        {
            var pt = window.PointToClient(new PixelPoint(unchecked((short)(int)l), unchecked((short)((int)l >> 16))));
            if (settings.Locked || !art.HitAt(pt.X * 260 / window.Width, pt.Y * 192 / window.Height)) { handled = true; return -1; }
        }
        if (msg == 0x001e || msg == 0x001a) { CheckCalendar(true); return 0; }
        if (msg == 0x2b1 && w is 7 or 8) locked = w == 7;
        else if (msg == 0x218 && w is 4 or 7 or 18) asleep = w == 4;
        else return 0;
        CheckCalendar(true);
        if (settings.Enabled) { suspended = Blocked(); Update(); }
        return 0;
    }
    bool Blocked() => !simulated && (asleep || locked || Platform.Blocked());
    partial void Pat();
    partial void Setup();
    partial void Enabled();
    partial void Disabled();
    public void Dispose() { StopCalendar(); CloseQuick(); picker?.Close(); if (OperatingSystem.IsWindows() && hwnd != 0) Platform.Unregister(hwnd); water.Stop(); guard.Stop(); input?.Dispose(); art.Start(false); if (settings.Enabled) { Save(); Disabled(); } art.Photo?.Dispose(); info?.Close(); window.Close(); }
}
