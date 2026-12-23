using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using System.Diagnostics;

namespace ZouzhiPaws;

public sealed class Paws : Application
{
    [STAThread] public static int Main(string[] args)
    {
        var app=AppBuilder.Configure<Paws>().UseSkia().UseHarfBuzz();
#if PAW_MAC
        app.UseAvaloniaNative();
#else
        app.UseWin32().With(new Win32PlatformOptions{RenderingMode=[Win32RenderingMode.Software],DpiAwareness=Win32DpiAwareness.PerMonitorDpiAware});
#endif
        return app.StartWithClassicDesktopLifetime(args,ShutdownMode.OnExplicitShutdown);
    }
    public override void Initialize(){RequestedThemeVariant=Avalonia.Styling.ThemeVariant.Light;Styles.Add(new FluentTheme());}
    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();
        var d=(IClassicDesktopStyleApplicationLifetime)ApplicationLifetime!;
        var trayImage=new WindowIcon(new MemoryStream(PublicFiles.Resource("PawIcon")));
#if PROOF
        DispatcherTimer.RunOnce(async()=>await Proof.Run(d),TimeSpan.FromMilliseconds(100));return;
#else
        if(OperatingSystem.IsWindows() && Path.GetFileName(Environment.ProcessPath)!.StartsWith("ZouzhiTravel-Setup",StringComparison.OrdinalIgnoreCase))
        {Install(d);return;}
        var root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ZouzhiTravel");
        Directory.CreateDirectory(root);
        FileStream lease;
        try{lease=new FileStream(Path.Combine(root,"instance.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
        catch(IOException){d.Shutdown();return;}
        var tray=new NativeMenu();
        var icon=new TrayIcon{Icon=trayImage,
            ToolTipText="走之旅行 · 神兽桌宠键盘",Menu=tray,IsVisible=true};
        TrayIcon.SetIcons(this,new TrayIcons{icon});
        var pet=new Companion(tray,root);
        pet.QuitPreview=()=>d.Shutdown();
        var exit=new NativeMenuItem("退出");exit.Click+=(_,_)=>d.Shutdown();tray.Add(exit);
        d.Exit+=(_,_)=>{pet.Dispose();icon.Dispose();lease.Dispose();};
        if(!pet.window.IsVisible)pet.Ask();
#endif
    }
    internal static Window Install(IClassicDesktopStyleApplicationLifetime d)
    {
        var panel=new StackPanel{Margin=new Thickness(28),Spacing=15};
        var w=new Window{Title="走之旅行 · 安装桌宠",Width=426,SizeToContent=SizeToContent.Height,
            WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=Brush.Parse("#FFF9EF"),Content=panel};
        panel.Children.Add(new TextBlock{Text="让小伙伴陪你攒旅费",FontSize=24,FontWeight=FontWeight.Bold,Foreground=Brush.Parse("#295343")});
        var msg=new TextBlock{Text="免费使用  /  免登录  /  无需管理员权限\n\n开启后对应键帽短暂亮起，旁人可见，可在托盘关闭单键亮灯。常用键只在本次运行内按亮灯次数汇总，不落盘。不会采集输入内容，旅行明信片由你决定是否分享。\n\n更新前请先退出旧版本。",TextWrapping=TextWrapping.Wrap,Foreground=Brush.Parse("#514839")};
        panel.Children.Add(msg);
        var button=new Button{Content="安装到当前用户并打开",Padding=new Thickness(18,10),CornerRadius=new CornerRadius(18),Background=Brush.Parse("#305841"),Foreground=Brushes.White};
        button.Click+=(_,_)=>{
            try
            {
                var dir=Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","ZouzhiTravel"));
                if(dir.Attributes.HasFlag(FileAttributes.ReparsePoint))throw new IOException();
                var file=Path.Combine(dir.FullName,"ZouzhiTravel.exe");
                if(File.Exists(file) && (File.GetAttributes(file).HasFlag(FileAttributes.ReparsePoint) ||
                    FileVersionInfo.GetVersionInfo(file).ProductName!="ZouzhiTravel"))throw new IOException();
                var stage=Path.Combine(dir.FullName,Guid.NewGuid().ToString("N")+".tmp");
                File.Copy(Environment.ProcessPath!,stage,false);
                try {File.Move(stage,file,true);} finally {File.Delete(stage);}
                Process.Start(new ProcessStartInfo(file){UseShellExecute=false});w.Close();
            }catch{msg.Text="安装未完成，请先退出正在运行的桌宠并检查当前用户目录权限。";}
        };
        panel.Children.Add(button);
        w.Closed+=(_,_)=>d.Shutdown();w.Show();return w;
    }
}
internal sealed partial class Companion {internal void Ask()=>Consent();}
