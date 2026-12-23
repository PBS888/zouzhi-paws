using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using System.Text.Json;
using System.Diagnostics;

namespace ZouzhiPaws;
internal sealed partial class Options
{
    public bool TravelNotes {get;set;}
    public string Gift {get;set;}="";
    public int Destination {get;set;}
}

internal static class Travel
{
    internal static readonly string[] Names=["川西雪山","新疆阿勒泰","云南洱海","海岛落日","桃花岛"];
    internal static readonly string[] Wear=["冰晶徽章","小草帽","胶片相机","落日墨镜","桃花发夹"];
    internal static readonly (string,string)[] Palette=[("8DA5B4","DBE7ED"),("7D9D81","DDEAD0"),("589B9C","C1E6DF"),("CB8668","FBD4AB"),("BF8095","F7DCE6")];
    internal static readonly int[] Milestones=[0,1000,3000,8000];
    internal static int Tier(int total)=>total>=8000?3:total>=3000?2:total>=1000?1:0;
}

internal sealed class Daybook
{
    public DateOnly activeDate {get;set;}
    public int knocks {get;set;}
    public int pats {get;set;}
    public bool evening {get;set;}
    internal bool Advance(DateTimeOffset now)
    {
        var date=LocalDay.GetLocalDateKey(now);
        if(date==activeDate)return false;
        activeDate=date;
        knocks=pats=0;evening=false;
        return true;
    }
    internal int Count(DateTimeOffset now)
    {
        Advance(now);
        int old=Travel.Tier(knocks++);
        return Travel.Tier(knocks)>old?old+1:0;
    }
}

internal sealed partial class Companion
{
    const string PublicNotice=Notice+"。\n\n开启后，按键位置用于本地短暂亮灯和常用键显示，旁人可见，托盘可关闭单键亮灯。不会读取输入文字、窗口标题或剪贴板内容。常用键仅汇总本次运行的键帽亮灯次数，不保存顺序，不写入磁盘，可在旅行装扮关闭。只保存当日敲击和摸摸总次数，午夜自动换日。复制明信片仅写入图片。\n\n免登录。启动时读取公开版本与活动配置，开启后读取公开名单及相册，按神兽缓存当前和备用缩略图。联网请求会向站点暴露 IP，不附加统计或账号信息。可随时在托盘暂停。\n\nmacOS 请在系统设置的隐私与安全性中允许输入监控，系统要求时再开启辅助功能。";
    PublicFiles album=null!;
    Daybook book=null!;
    List<Pet> pets=[];
    Campaign campaign=null!;
    Manifest? newer;
    NativeMenuItem total=null!,updateItem=null!;
    string catalogueStatus="离线相册";
    readonly HashSet<string> newcomers=[];
    bool refreshing,dirty,closed;
    Action? showSync;
    readonly CancellationTokenSource lifetime=new();
    readonly DispatcherTimer midnight=new(), poll=new(){Interval=TimeSpan.FromSeconds(30)};
    readonly DispatcherTimer refresh=new(){Interval=TimeSpan.FromMinutes(10)};
    TimeProvider clock=TimeProvider.System;
    TextBlock? favoriteLabel;
    // Only tally displayed keycap artwork. No raw events or key identities in Daybook.
    readonly int[] lights = new int[Keybed.Caps.Length];
    int mostLit = -1;
    string FavoriteKey => settings.PauseFavorites || settings.HideKeyLight ? "已关闭"
        : mostLit < 0 ? "暂无" : $"{Keybed.Caps[mostLit].Name} · {lights[mostLit]:N0} 次";
    bool GiftOpen=>settings.Gift==campaign.id;
    bool CanWear(int i)=>i==4?GiftOpen:i>=0 && i<=Travel.Tier(book.knocks);

    // Pin the same companion even after a rename or a feed reorder.
    internal const string DefaultPetId="4e146ef356e141d6b39027e5f6b23cdf";
    static List<Pet> DefaultFirst(List<Pet> roster)=>
        roster.OrderByDescending(p=>p.Id==DefaultPetId).ToList();
    static Pet PreferredPet(List<Pet> roster,string saved)=>roster.Find(p=>p.Id==saved)??roster[0];

    partial void Setup()
    {
        art.TopSpace=48;
        album=new(root);
        pets=DefaultFirst(album.Offline<List<Pet>>("pets.json",PublicFiles.Roster));
        campaign=album.Offline<Campaign>("campaign.json",PublicFiles.Offer);
        book=album.Read("day.json",new Daybook());
        if(book.knocks<0 || book.pats<0)book=new();
        total=Add("",()=>{});total.IsEnabled=false;
        Add("切换神兽",Pick);
        SetupAvatars();
        Add("保存今日明信片",()=>Export(false));
        Add("复制今日明信片",()=>Export(true));
        Add("看看公开相册",OpenAlbum);
        updateItem=Add("走之旅行 · 下载页",OpenDownload);
        midnight.Tick+=(_,_)=>CheckCalendar(true);
        poll.Tick+=(_,_)=>{CheckCalendar(true);Evening(clock.GetLocalNow());};
        refresh.Tick+=(_,_)=>{if(picker==null) Fetch();SyncAvatar(true);};
        CheckCalendar(true);Select(PreferredPet(pets,settings.Pet));
        if(!simulated){poll.Start();_ = News();}
    }
    async Task News()
    {
        try
        {
            var m=await album.Load<Manifest>("latest.json",PublicFiles.Release,lifetime.Token);
            if(!closed && Version.Parse(m.version)>typeof(Companion).Assembly.GetName().Version!)
            {
                newer=m;updateItem.Header="🔴  新版 "+m.version+" · 打开下载页";
                if(tripButton!=null)tripButton.Content="旅行 ●";
            }
        }catch { }
        try
        {
            var offer=await album.Load<Campaign>("campaign.json",PublicFiles.Offer,lifetime.Token);
            if(!closed){campaign=offer;ApplySkin();}
        }catch { }
    }
    void Select(Pet chosen)
    {
        settings.Pet=chosen.Id;art.PetName=chosen.Name;art.PandaIllustration=chosen.Name=="panda";
        if(petTitle!=null)petTitle.Text=chosen.Name;
        faceRequest?.Cancel();faceRequest=null;
        face=album.RestoreAvatar(chosen);retryFace=false;
        DrawFace(chosen);
        SyncAvatar(true);
    }
    async void Fetch()
    {
        if(closed || refreshing || simulated || !settings.Enabled)return;
        refreshing=true;catalogueStatus="正在同步…";showSync?.Invoke();
        try
        {
            var all=DefaultFirst(await album.Load<List<Pet>>("pets.json",PublicFiles.Roster,lifetime.Token));
            if(closed)return;
            var ids=all.Select(x=>x.Id).ToHashSet();
            newcomers.IntersectWith(ids);newcomers.UnionWith(ids.Except(pets.Select(x=>x.Id)));
            bool changed=!pets.SequenceEqual(all);
            pets=all;
            if(changed){Select(PreferredPet(all,settings.Pet));refreshPicker?.Invoke();}
            catalogueStatus="公开相册 · "+pets.Count+" 位";showSync?.Invoke();
            await Parallel.ForEachAsync(all,new ParallelOptions{MaxDegreeOfParallelism=3,CancellationToken=lifetime.Token},
                async(p,ct)=>await album.Cache(p,ct));
            if(closed)return;
            foreach(var p in all)refreshPhoto?.Invoke(p);
            if(art.Photo==null)DrawFace(pets.First(x=>x.Id==settings.Pet));
        }
        catch {catalogueStatus="离线相册 · "+pets.Count+" 位";}
        finally{refreshing=false;if(!closed)showSync?.Invoke();}
    }
    partial void Enabled(){if(!simulated){avatarReady=true;refresh.Start();Fetch();SyncAvatar(true);}}
    partial void Disabled(){avatarReady=false;refresh.Stop();faceRequest?.Cancel();faceRequest=null;Persist();}
    void Persist()
    {
        if(dirty && !simulated)
        {
            dirty=!album.Write("day.json",JsonSerializer.SerializeToUtf8Bytes(book));
            if(dirty)status.Header="今日统计暂未保存";
        }
    }
    void StopCalendar()
    {
        closed=true;midnight.Stop();poll.Stop();refresh.Stop();lifetime.Cancel();
        DismissTravel();Persist();
    }
    void CheckCalendar(bool refreshZone=false)
    {
        if(closed || book==null)return;
        if(refreshZone&&!simulated)TimeZoneInfo.ClearCachedData();
        var now=clock.GetLocalNow();
        if(book.Advance(now))
        {
            Array.Clear(lights); mostLit = -1;
            dirty=true;
            if(!CanWear(settings.Destination)){settings.Destination=0;Save();}
            started=last=0;
            art.Bubble=null;links=false;
            faceRequest?.Cancel();faceRequest=null;
            SyncAvatar();
        }
        if(!simulated)
        {
            midnight.Stop();midnight.Interval=LocalDay.UntilMidnight(now,clock.LocalTimeZone);midnight.Start();
        }
        ApplySkin();ShowTotals();Persist();
    }
    void ShowTotals()
    {
        var line=$"今日敲击 {book.knocks:N0} 次";
        if(total.Header!=line)total.Header=line;
        if(favoriteLabel==null)return;
        favoriteLabel.Text = line + "   ·   常用键 " + FavoriteKey;
    }
    Control FavoriteBar()
    {
        favoriteLabel=Label("",12,"#456554");
        ShowTotals();return favoriteLabel;
    }
    partial void Pat(){CheckDate();book.pats++;dirty=true;}
    DateTimeOffset CheckDate()
    {
        var now=clock.GetLocalNow();
        if(book.activeDate!=LocalDay.GetLocalDateKey(now)){CheckCalendar(true);now=clock.GetLocalNow();}
        return now;
    }
    long started,last;
    void Flash(Rect cap)
    {
        if(!art.Running || closed || settings.HideKeyLight) return;
        art.Light(cap);
        if(settings.PauseFavorites || cap == default) return;
        CheckDate();
        for(int i = 0; i < Keybed.Caps.Length; i++)
        {
            if(Keybed.Caps[i].Bounds != cap) continue;
            lights[i]++;
            // Resolve ties by fixed layout order, independent of typing order.
            if(mostLit < 0 || lights[i] > lights[mostLit] ||
               (lights[i] == lights[mostLit] && i < mostLit)) mostLit = i;
            break;
        }
    }
    void OnBeat(Beat beat)
    {
        if(!art.Running || closed)return;
        art.Tap(beat);
        if(!beat.Down)return;
        var now=CheckDate();
        var tier=book.Count(now);dirty=true;
        if(favoriteLabel!=null || book.knocks%10==1)ShowTotals();
        if(trip!=null && (tier>0 || book.knocks%10==0))refreshTrip?.Invoke();
        if(tier>0)
        {
            settings.Destination=tier;ApplySkin();Save();art.Pat();
            Note("解锁了"+Travel.Wear[tier],false);
        }
        var tick=Environment.TickCount64;
        if(started==0 || tick-last>180000)started=tick;
        last=tick;
        if(settings.TravelNotes && tick-started>=3600000 && art.Bubble==null)
        {
            started=tick;Note("歇一歇，去看海风吧 ↗",true);
        }
    }
    void Evening(DateTimeOffset now)
    {
        if(settings.TravelNotes && art.Running && !book.evening && now.Hour==18 && art.Bubble==null)
        {book.evening=true;dirty=true;Note("给今天留一点晚霞 ↗",true);}
    }
    int message;
    bool links;
    void Note(string text,bool clickable)
    {
        if(!art.Running)return;
        var id=++message;links=clickable;art.Bubble=text;art.InvalidateVisual();
        DispatcherTimer.RunOnce(()=>{if(id==message){art.Bubble=null;links=false;art.InvalidateVisual();}},TimeSpan.FromSeconds(7));
    }
    bool OpenBubble(Point point)
    {
        if(!links || art.Bubble==null || point.Y>art.Bounds.Height*28/(192+art.TopSpace) || point.X<art.Bounds.Width*78/260)return false;
        OpenAlbum();return true;
    }
    void OpenAlbum()=>Browse(pets.Find(p=>p.Id==settings.Pet)?.album??PublicFiles.Site.AlbumUrl);
    void OpenDownload()=>Browse(PublicFiles.Site.BaseUrl);
    void Browse(string url)
    {
        if(simulated)return;
        try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
        catch{Note("暂时无法打开浏览器",false);}
    }
}
