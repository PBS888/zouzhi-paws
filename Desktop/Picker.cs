using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace ZouzhiPaws;

internal sealed partial class Companion
{
    Window? picker;
    Action? refreshPicker;
    Action<Pet>? refreshPhoto;
    const int PageSize = 6;
    void Pick()
    {
        CloseQuick();
        if (!settings.Enabled) { Consent(); return; }
        if (picker != null) { picker.Activate(); return; }
        var panel = new DockPanel { Margin = new Thickness(20) };
        var head = new StackPanel { Spacing = 8, Margin = new Thickness(4, 0, 4, 10) };
        DockPanel.SetDock(head, Dock.Top);
        panel.Children.Add(head);
        var syncBar = new DockPanel();
        var statusText = Label("", 13, "#567561");
        statusText.Name = "SyncStatus";
        var reload = Pill("立即同步", Fetch);
        reload.Name = "Reload";
        DockPanel.SetDock(reload, Dock.Right);
        var index = Math.Max(0, pets.FindIndex(p => p.Id == settings.Pet)) / PageSize;
        var onlyNew = false;
        var recent = Pill("看新同事", () => { onlyNew = !onlyNew; index = 0; refreshPicker?.Invoke(); }, "#FBE3CD", "#82452B");
        recent.Name = "Recent";
        recent.Margin = new Thickness(0,0,8,0);
        DockPanel.SetDock(recent, Dock.Right);
        syncBar.Children.Add(reload); syncBar.Children.Add(recent); syncBar.Children.Add(statusText);
        head.Children.Add(syncBar);
        showSync = () => { statusText.Text = catalogueStatus; reload.IsEnabled = !refreshing; };
        showSync();
        var title = Label("今天想和谁一起上班？", 22, "#47382E");
        title.FontWeight = FontWeight.SemiBold;
        head.Children.Add(title);
        var search = new TextBox
        {
            Name = "FindPet", PlaceholderText = "搜索神兽名字", MaxLength = 48,
            Background = Brush.Parse("#FFFEFA"), Foreground = Brush.Parse("#443A2E"),
            BorderBrush = Brush.Parse("#D9CEBA"), CornerRadius = new CornerRadius(14),
            Padding = new Thickness(13, 8)
        };
        var bar = new DockPanel();
        var clear = Pill("清空", () => { search.Text = ""; search.Focus(); });
        clear.Name = "Clear";
        clear.Margin = new Thickness(8,0,0,0);
        DockPanel.SetDock(clear,Dock.Right);
        bar.Children.Add(clear);
        bar.Children.Add(search);
        head.Children.Add(bar);
        var foot = new DockPanel { Margin = new Thickness(4, 10, 4, 0) };
        DockPanel.SetDock(foot, Dock.Bottom);
        panel.Children.Add(foot);
        var back = Pill("‹  上一页", () => { index--; refreshPicker?.Invoke(); });
        var next = Pill("下一页  ›", () => { index++; refreshPicker?.Invoke(); });
        back.Name="Back"; next.Name="Next";
        DockPanel.SetDock(back,Dock.Left);DockPanel.SetDock(next,Dock.Right);
        var page = Label("", 13, "#5F6F5D");
        page.HorizontalAlignment = HorizontalAlignment.Center;
        foot.Children.Add(back);foot.Children.Add(next);foot.Children.Add(page);
        var grid = new UniformGrid { Columns = 3, Rows = 2, Name = "Cards" };
        var empty = Label("没有找到，换个名字试试吧", 15, "#765C45");
        empty.HorizontalAlignment = HorizontalAlignment.Center;
        var container = new Grid();
        container.Children.Add(grid); container.Children.Add(empty);
        panel.Children.Add(new ScrollViewer { Content = container });
        var dialog = picker = new Window
        {
            Title = "走之 · 切换神兽", Width = 498, Height = 544, CanResize = false,
            Topmost = true, Background = Brush.Parse("#FCF6EB"), Content = panel,
            WindowStartupLocation = WindowStartupLocation.CenterScreen
        };
        var live = new Avalonia.Threading.DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        live.Tick += (_,_) => { if (picker == dialog) Fetch(); };
        var views = new Dictionary<string, Portrait>();
        void Release()
        {
            grid.Children.Clear();
            foreach (var v in views.Values) v.Photo?.Dispose();
            views.Clear();
        }
        void Choose(Pet pet)
        {
            newcomers.Remove(pet.Id);
            Select(pet); Save(); dialog.Close();
            if (art.Running) art.Pat();
            ShowQuick(false, true);
        }
        void Paint()
        {
            Release();
            var query = search.Text?.Trim() ?? "";
            recent.IsVisible = newcomers.Count != 0;
            if (!recent.IsVisible) onlyNew = false;
            recent.Content = onlyNew ? "显示全部" : "看新同事";
            var found = pets.Where(p => (!onlyNew || newcomers.Contains(p.Id)) &&
                p.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
            int pages = Math.Max(1, (found.Count + PageSize - 1) / PageSize);
            index = Math.Clamp(index,0,pages-1);
            back.IsEnabled = index > 0;
            next.IsEnabled = index + 1 < pages;
            clear.IsEnabled = !string.IsNullOrEmpty(search.Text);
            page.Text = found.Count == 0 ? "0 位" : $"{index+1} / {pages}   ·   共 {found.Count} 位";
            empty.IsVisible = found.Count == 0;
            empty.Text = pets.Count == 0 ? "还没有相册缓存，请联网后刷新" : "没有找到，换个名字试试吧";
            foreach (var p in found.Skip(index*PageSize).Take(PageSize))
            {
                var active = settings.Pet == p.Id;
                var portrait = new Portrait
                {
                    Width=110, Height=81, Skin=settings.Skin, PandaIllustration=p.Name=="panda",
                    Photo=PublicFiles.Decode(album.RestoreAvatar(p).Current) ?? album.Photo(p), Override=1200
                };
                views[p.Id] = portrait;
                var body = new StackPanel { Width = 116, Spacing = 3 };
                body.Children.Add(portrait);
                var name = Label((active ? "✓  " : newcomers.Contains(p.Id) ? "新 · " : "") + p.Name, 16, "#45352A");
                name.FontWeight = FontWeight.SemiBold;
                body.Children.Add(name);
                body.Children.Add(Label(p.Growth, 12, "#51685A"));
                var tile = new Button
                {
                    Content=body, Tag=p.Id, Margin=new Thickness(4), Padding=new Thickness(8,6,8,9),
                    CornerRadius=new CornerRadius(17), HorizontalAlignment=HorizontalAlignment.Stretch,
                    HorizontalContentAlignment=HorizontalAlignment.Center,
                    Background=Brush.Parse(active ? "#DEEBDA" : "#FFFCF5"),
                    BorderBrush=Brush.Parse(active ? "#819D84" : "#EBDFCE"), BorderThickness=new Thickness(1)
                };
                Avalonia.Automation.AutomationProperties.SetName(tile, p.Name);
                tile.Click += (_,_)=>Choose(p);
                grid.Children.Add(tile);
            }
        }
        refreshPicker = Paint;
        refreshPhoto = p => { if(views.TryGetValue(p.Id,out var v) && v.Photo==null){v.Photo=album.Photo(p);v.InvalidateVisual();} };
        search.TextChanged += (_,_) => { if (picker==dialog) { index=0; Paint(); } };
        dialog.KeyDown += (_,e) =>
        {
            if(e.Key == Key.Escape) dialog.Close();
            else if(e.Key==Key.PageDown && next.IsEnabled){ index++; refreshPicker?.Invoke(); }
            else if(e.Key==Key.PageUp && back.IsEnabled){ index--; refreshPicker?.Invoke(); }
            else return;
            e.Handled=true;
        };
        dialog.Closed += (_,_) => { live.Stop(); picker=null; showSync=null; refreshPicker=null; refreshPhoto=null; Release(); };
        Paint();
        dialog.Show();
        dialog.Activate();
        search.Focus();
        live.Start();
        Fetch();
    }
}
