using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace ZouzhiPaws;

internal sealed partial class Companion
{
    Window? trip;
    Button? tripButton;
    Action? refreshTrip;
    void ApplySkin()
    {
        int style=CanWear(settings.Destination)?settings.Destination:0;
        if(art.Skin!=style){art.Skin=settings.Skin=style;art.InvalidateVisual();refreshPicker?.Invoke();}
        refreshTrip?.Invoke();
    }
    Control TravelActions()
    {
        var bar=new Avalonia.Controls.Primitives.UniformGrid{Columns=3,Rows=1};
        tripButton=Pill(newer==null?"旅行装扮":"旅行 ●",TravelPanel);
        if(newer!=null)tripButton.Foreground=Brush.Parse("#A43A24");
        bar.Children.Add(tripButton);
        bar.Children.Add(Pill("保存明信片",()=>Export(false),"#F3E2CD","#72452C"));
        bar.Children.Add(Pill("复制图片",()=>Export(true)));
        foreach(Button b in bar.Children)
        {
            b.Padding=new Thickness(4,3);b.Margin=new Thickness(2,0);b.HorizontalAlignment=HorizontalAlignment.Stretch;
        }
        return bar;
    }
    void DismissTravel()
    {
        trip?.Close();art.Bubble=null;links=false;started=last=0;
    }
    bool Redeem(string text)
    {
        if(text.Trim()!=campaign.code)return false;
        settings.Gift=campaign.id;settings.Destination=4;Save();ApplySkin();return true;
    }
    void TravelPanel()
    {
        CloseQuick();
        if(trip!=null){trip.Activate();return;}
        CheckCalendar();
        var body=new StackPanel{Margin=new Thickness(24,18),Spacing=9};
        var dialog=trip=new Window{Title="走之旅行 · 我的旅行装扮",Width=418,Height=606,
            WindowStartupLocation=WindowStartupLocation.CenterScreen,CanResize=false,Topmost=true,
            Background=Brush.Parse("#FFFAF0"),Content=new ScrollViewer{Content=body}};
        body.Children.Add(Label("ZOUZHI   /   TRAVEL CLUB",11,"#557563"));
        var head=Label("",21,"#254838");head.FontWeight=FontWeight.Bold;
        body.Children.Add(head);
        body.Children.Add(Label("每天零点重新出发，活动装扮可跨天保留。",13,"#795D48"));
        var choices=new Button[5];
        for(int i=0;i<choices.Length;i++)
        {
            int n=i;
            var b=choices[n]=Pill("",()=>{
                CheckCalendar();
                if(!CanWear(n))return;
                settings.Destination=n;Save();ApplySkin();art.Pat();
            },"#"+Travel.Palette[n].Item2,"#354738");
            b.HorizontalAlignment=HorizontalAlignment.Stretch;
            b.HorizontalContentAlignment=HorizontalAlignment.Left;
            b.BorderThickness=new Thickness(1.6);
            body.Children.Add(b);
        }
        refreshTrip=()=>{
            head.Text=$"今日已敲击 {book.knocks:N0} 次";
            for(int i=0;i<5;i++)
            {
                bool selected=art.Skin==i;
                var suffix=selected?"已穿戴":CanWear(i)?"穿戴":i==4?"福利口令":$"还差 {Travel.Milestones[i]-book.knocks:N0} 次";
                choices[i].Content=$"{Travel.Names[i]}    /    {Travel.Wear[i]}       {suffix}";
                choices[i].BorderBrush=selected?Brush.Parse("#406553"):Brushes.Transparent;
            }
        };
        refreshTrip();
        var box=new TextBox{PlaceholderText="输入福利口令",MaxLength=32,CornerRadius=new CornerRadius(13)};
        var hint=Label("口令仅在本机匹配",12,"#716349");
        var row=new DockPanel();
        var go=Pill("兑换",()=>{hint.Text=Redeem(box.Text??"")?"已穿上桃花发夹！":"口令不匹配，请再试一次";box.Text="";});
        go.Margin=new Thickness(8,0,0,0);DockPanel.SetDock(go,Dock.Right);row.Children.Add(go);row.Children.Add(box);
        body.Children.Add(row);body.Children.Add(hint);
        var notes=new CheckBox{Content="旅行寄语 · 连续敲击一小时或傍晚轻提醒",IsChecked=settings.TravelNotes,Foreground=Brush.Parse("#405945")};
        notes.IsCheckedChanged+=(_,_)=>{settings.TravelNotes=notes.IsChecked==true;started=last=0;Save();if(!settings.TravelNotes&&links){links=false;art.Bubble=null;art.InvalidateVisual();}};
        body.Children.Add(notes);
        var favorites=new CheckBox{Content="显示常用键（仅本次运行，随亮灯统计）",IsChecked=!settings.PauseFavorites,Foreground=Brush.Parse("#405945")};
        favorites.IsCheckedChanged+=(_,_)=>{settings.PauseFavorites=favorites.IsChecked!=true;ShowTotals();Save();};
        body.Children.Add(favorites);
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,Spacing=7};
        buttons.Children.Add(Pill("公开相册",OpenAlbum));
        buttons.Children.Add(Pill("隐私说明",Consent));
        buttons.Children.Add(Pill(newer==null?"下载页":"● 有新版",OpenDownload,"#FAE4D1","#8C422D"));
        body.Children.Add(buttons);
        if(newer!=null)body.Children.Add(new TextBlock{Text=newer.version+" · "+newer.notes,TextWrapping=TextWrapping.Wrap,Foreground=Brush.Parse("#914432")});
        dialog.Activated+=(_,_)=>CheckCalendar(true);
        dialog.Closed+=(_,_)=>{trip=null;refreshTrip=null;};dialog.Show();
    }
}
internal sealed partial class Portrait
{
    internal string? Bubble;
    void DrawTravel(DrawingContext c,long t,Action<string,double,double,double,string> label)
    {
        void E(string col,double x,double y,double w,double h)=>c.DrawEllipse(B(col),null,new Point(x,y),w,h);
        void R(string col,double x,double y,double w,double h,double r)=>c.DrawRectangle(B(col),null,new Rect(x,y,w,h),r,r);
        var box=Photo==null?default:PhotoBox();
        var shift=Photo==null?default:Skin switch
        {
            1=>new Vector(box.X+24-108,box.Y-18),
            2=>new Vector(box.Right-178,0),
            3=>new Vector(0,box.Y-68),
            _=>new Vector(box.Right-184,box.Y-24)
        };
        using(c.PushTransform(Matrix.CreateTranslation(shift)))
        switch(Skin)
        {
            case 0:
                E("FFF9EA",174,37,15,15);E("628F9D",174,37,12.6,12.6);
                for(int i=0;i<6;i++)
                {
                    using var axis=c.PushTransform(Matrix.CreateRotation(i*Math.PI/3,new Point(174,37)));
                    R("FFFFFF",173.1,27.5,1.8,10,1);E("FFFFFF",171.8,30.8,1.2,1.2);E("FFFFFF",176.2,30.8,1.2,1.2);
                }
                break;
            case 1:
                using(c.PushTransform(Matrix.CreateRotation(-.26,new Point(108,31))))
                { E("DEA556",108,25,23,16);R("AB633D",85,27,46,7,3);E("F6CD7C",108,35,37,6); }
                break;
            case 2:
                R("533F33",164,86,36,26,6);R("E7C399",165,92,34,13,1);
                R("533F33",169,82,10,6,2);E("FFFAED",183,99,10,10);E("314C51",183,99,7,7);E("FFFFFF",180,97,2,2);break;
            case 3:
                R("473B3A",83,65,94,5,2);
                foreach(var x in new[]{88,135}){R("473B3A",x,64,37,23,10);R("73615C",x+5,67,20,4,2);}break;
            case 4:
                for(int i=0;i<5;i++)E("EF8B9F",169+11*Math.Cos(1.257*i),35+11*Math.Sin(1.257*i),8,8);
                E("FFDA81",169,35,7,7);break;
        }
        if(Bubble!=null)
        {
            using var top=c.PushTransform(Matrix.CreateTranslation(0,-TopSpace));
            R("405C4A",78,1,180,27,13);
            label(Bubble,168,5,13,"FFFAEB");
        }
    }
}
