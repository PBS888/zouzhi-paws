using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace ZouzhiPaws;

internal sealed partial class Companion
{
    Window? quick;
    TextBlock? reply;
    readonly DispatcherTimer closeDelay = new() { Interval = TimeSpan.FromSeconds(12) };
    int greeting;
    internal Action? QuitPreview { get; set; }
    static readonly string[] Responses =
    [
        "蹭蹭你的手，再摸一下嘛。",
        "呼噜呼噜……这里刚刚好！",
        "你负责打字，我负责可爱。",
        "偷懒十秒？我帮你看着键盘。",
        "今天也很努力，给你盖个爪印！",
        "摸摸收到，回赠一个抱抱。"
    ];

    static TextBlock Label(string text, double size, string color) => new()
    {
        Text = text, FontSize = size, Foreground = Brush.Parse(color),
        TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center
    };

    static Button Pill(string text, Action click, string background = "#E4EDDF", string ink = "#345C4A")
    {
        var button = new Button
        {
            Content = text, Foreground = Brush.Parse(ink), Background = Brush.Parse(background),
            BorderThickness = new Thickness(0), CornerRadius = new CornerRadius(15),
            Padding = new Thickness(12, 7), FontSize = 13, MinHeight = 32,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        button.Click += (_, _) => click();
        return button;
    }

    void PetClick(bool head)
    {
        if (!settings.Enabled || settings.Locked || suspended || presenting) return;
        if (picker != null) { picker.Activate(); return; }
        if (quick != null) { if (head) Speak(true); else CloseQuick(); return; }
        ShowQuick(head);
    }

    Action? redrawOptions;
    TextBlock? petTitle;
    void Play(Trick kind)
    {
        if (reply == null || !art.Running) return;
        art.Play(kind);
        reply.Text = kind == Trick.Snack ? "啊呜！最后一口留给你。" : "啪！给今天的你加个油！";
        closeDelay.Stop(); closeDelay.Start();
    }

    Control Choices(string title, string[] labels, Func<int> current, Action<int> set, string[]? colors = null)
    {
        var line = new DockPanel();
        var heading = Label(title, 13, "#695749");
        heading.Width = 72;
        DockPanel.SetDock(heading,Dock.Left);
        line.Children.Add(heading);
        var group = new Avalonia.Controls.Primitives.UniformGrid { Columns = labels.Length, Rows = 1 };
        foreach (var i in Enumerable.Range(0, labels.Length))
        {
            var button = Pill(labels[i], () => set(i));
            button.Padding = new Thickness(1,3); button.Margin = new Thickness(2,0);
            button.MinHeight = 29; button.FontSize = 12;
            button.HorizontalAlignment = HorizontalAlignment.Stretch;
            button.BorderThickness = new Thickness(1.5);
            Avalonia.Automation.AutomationProperties.SetName(button, title + " " + labels[i]);
            redrawOptions += () =>
            {
                bool on = current() == i;
                button.Background = Brush.Parse(colors?[i] ?? (on ? "#436B55" : "#F3ECDF"));
                button.Foreground = Brush.Parse(on && colors == null ? "#FFFFFF" : "#433E33");
                button.BorderBrush = on && colors != null ? Brush.Parse("#426650") : Brushes.Transparent;
                button.FontWeight = on ? FontWeight.Bold : FontWeight.Normal;
            };
            group.Children.Add(button);
        }
        line.Children.Add(group);
        return line;
    }

    void Speak(bool touch)
    {
        if (reply == null) return;
        if (touch && art.Running)
        {
            art.Pat();
            Pat();
            reply.Text = Responses[greeting++ % Responses.Length];
        }
        else reply.Text = paused ? "我在休息，随时可以叫醒我。" :
            DateTime.Now.Hour switch
            {
                < 6 => "夜深啦，陪你收个尾就休息吧。",
                < 12 => "早安！爪子热好了，开工吧。",
                < 18 => "伸个懒腰，我陪你一起加油。",
                _ => "辛苦啦，别忘了早点回家。"
            };
        closeDelay.Stop();
        closeDelay.Start();
    }

    void CloseQuick()
    {
        closeDelay.Stop();
        quick?.Close();
    }

    void QuickExit()
    {
        CloseQuick();
        if (QuitPreview != null) QuitPreview();
        else Disable();
    }

    void ShowQuick(bool touch, bool welcome = false)
    {
        if (quick != null || suspended || settings.Locked || presenting || !settings.Enabled) return;
        CheckCalendar();
        var stack = new StackPanel { Spacing = 8, Margin = new Thickness(16, 12, 16, 15) };
        var header = new DockPanel();
        var dismiss = Pill("×", CloseQuick, "#F4ECDF", "#745D4B");
        dismiss.Width = 26; dismiss.Height = 26; dismiss.MinHeight = 0; dismiss.Padding = new Thickness(0);
        Avalonia.Automation.AutomationProperties.SetName(dismiss, "收起");
        DockPanel.SetDock(dismiss, Dock.Right);
        header.Children.Add(dismiss);
        var daily=DailyControl();
        DockPanel.SetDock(daily,Dock.Right);header.Children.Add(daily);
        var title = petTitle = Label(art.PetName, 18, "#354F41");
        title.FontWeight = FontWeight.Bold;
        header.Children.Add(title);
        stack.Children.Add(header);
        reply = Label("", 14, "#6A5242");
        stack.Children.Add(reply);
        var actions = new Avalonia.Controls.Primitives.UniformGrid { Columns = 3, Rows = 1 };
        var touchButton = Pill(paused ? "叫醒我" : "摸摸头", () =>
        {
            if (paused) { paused = false; Update(); CloseQuick(); return; }
            Speak(true);
        }, "#FBE3CD", "#82452B");
        actions.Children.Add(touchButton);
        actions.Children.Add(Pill("喂小鱼干", () => Play(Trick.Snack), "#FBE3CD", "#82452B"));
        actions.Children.Add(Pill("击个掌", () => Play(Trick.HighFive), "#FBE3CD", "#82452B"));
        foreach (var b in actions.Children.OfType<Button>())
        {
            b.IsEnabled = b == touchButton || !paused;
            b.HorizontalAlignment = HorizontalAlignment.Stretch;
            b.Margin = new Thickness(2,0);
        }
        stack.Children.Add(actions);
        stack.Children.Add(new Border { Background=Brush.Parse("#EDE2D1"),Height=1,Margin=new Thickness(0,2) });
        stack.Children.Add(Choices("喝水提醒", WaterLabels, () => Array.IndexOf(Minutes,settings.Water), SetWater));
        stack.Children.Add(TravelActions());
        stack.Children.Add(Choices("桌宠大小", Sizes, () => settings.Scale, SetSize));
        redrawOptions?.Invoke();
        stack.Children.Add(FavoriteBar());
        var footer = new DockPanel();
        var exit = Pill("退出桌宠", QuickExit, "#F2EADF", "#744D40");
        exit.Margin = new Thickness(8,0,0,0);
        DockPanel.SetDock(exit,Dock.Right);
        footer.Children.Add(exit);
        var shuffle=Pill("随机换头像",ShuffleAvatar);
        shuffle.Margin=new Thickness(8,0,0,0);DockPanel.SetDock(shuffle,Dock.Right);
        footer.Children.Add(shuffle);
        var change = Pill("切换神兽", Pick, "#426C57", "#FFFFFF");
        change.HorizontalAlignment = HorizontalAlignment.Stretch;
        footer.Children.Add(change);
        stack.Children.Add(footer);
        var popup = quick = new Window
        {
            Title = "走之 · 桌宠小窝", Width = 358, Height = 318,
            ShowActivated = false, ShowInTaskbar = false, CanResize = false, Topmost = true,
            WindowDecorations = WindowDecorations.None, Background = Brushes.Transparent,
            TransparencyLevelHint = [WindowTransparencyLevel.Transparent],
            Content = new Border
            {
                Child = stack, CornerRadius = new CornerRadius(20), Background = Brush.Parse("#FFFAF0"),
                BorderBrush = Brush.Parse("#E1CEB3"), BorderThickness = new Thickness(1)
            }
        };
        popup.Closed += (_, _) => {
            dailyButton=null;
            closeDelay.Stop(); quick = null; reply = petTitle = favoriteLabel = null; redrawOptions = null; };
        popup.Activated += (_, _) => CheckCalendar();
        popup.KeyDown += (_, e) => { if (e.Key == Key.Escape) CloseQuick(); };
        popup.Deactivated += (_, _) => { if (quick == popup) CloseQuick(); };
        popup.PointerEntered += (_, _) => closeDelay.Stop();
        popup.PointerExited += (_, _) => { if (quick == popup) { closeDelay.Stop(); closeDelay.Start(); } };
        Speak(touch);
        if (welcome && reply != null) reply.Text = "换我来啦！今天就坐你旁边。";
        PositionQuick(popup);
        popup.Show();
        PositionQuick(popup);
    }

    void PositionQuick(Window popup)
    {
        var screen = window.Screens.ScreenFromWindow(window) ?? window.Screens.Primary;
        if (screen == null) return;
        double dpi = screen.Scaling;
        var area = screen.WorkingArea;
        var x = window.Position.X + (int)((window.Width - popup.Width) * dpi / 2);
        var y = window.Position.Y - (int)((popup.Height + 2) * dpi);
        if (y < area.Y)
        {
            y = window.Position.Y + (int)(window.Height * dpi);
            if (y + popup.Height * dpi > area.Bottom)
            {
                var left = window.Position.X - (int)((popup.Width + 4) * dpi);
                var right = window.Position.X + (int)((window.Width + 4) * dpi);
                if (left >= area.X || right + popup.Width * dpi <= area.Right)
                {
                    x = left >= area.X ? left : right;
                    y = window.Position.Y + (int)((window.Height - popup.Height) * dpi / 2);
                }
            }
        }
        popup.Position = Clamp(area, dpi, popup.Width, popup.Height, x, y);
    }
}
