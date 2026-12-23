using System.Text.Json;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;

namespace ZouzhiPaws;

internal sealed partial class Options
{
    public bool DailyAvatar {get;set;}=true;
}

internal sealed record AvatarImage(string Id,byte[] Jpeg);
internal sealed record AvatarPair(string Pet,DateOnly Day,AvatarImage? Current=null,AvatarImage? Spare=null);
internal sealed record AvatarResult(AvatarPair Pair,string Message,bool Retry=false);

internal sealed partial class PublicFiles
{
    static bool MediaId(string? id)=>id!=null && Regex.IsMatch(id,@"\A[a-f0-9]{32}\z");
    static string AvatarKey(Pet p)=>Valid(p) ? $"avatar-{p.Id}.json" : throw new InvalidDataException();

    // Store at most two thumbnails per companion. No names, captions or full catalogue on disk.
    internal AvatarPair RestoreAvatar(Pet p)
    {
        var empty=new AvatarPair(p.Id,default);
        try
        {
            string key=AvatarKey(p);
            if(new FileInfo(Path.Combine(root,key)).Length>3_000_000)return empty;
            var saved=Read(key,empty);
            if(saved.Pet!=p.Id)return empty;
            static bool Safe(AvatarImage? x)=>x!=null && MediaId(x.Id) && x.Jpeg!=null && ImageOK(x.Jpeg);
            return saved with {Current=Safe(saved.Current)?saved.Current:null,Spare=Safe(saved.Spare)?saved.Spare:null};
        }
        catch(IOException){return empty;}
        catch(UnauthorizedAccessException){return empty;}
    }
    internal bool SaveAvatar(Pet p,AvatarPair pair)=>pair.Pet==p.Id && Write(AvatarKey(p),JsonSerializer.SerializeToUtf8Bytes(pair));
    internal static Bitmap? Decode(AvatarImage? image)
    {
        if(image==null)return null;
        try {return Portrait.DecodePortrait(image.Jpeg);}
        catch{return null;}
    }
    internal static string[] Images(byte[] data,string pet)
    {
        using var doc=JsonDocument.Parse(data);
        return doc.RootElement.GetProperty("photos").EnumerateArray()
            .Where(x=>x.TryGetProperty("kind",out var kind) && kind.ValueEquals("image") &&
                x.TryGetProperty("pet_id",out var id) && id.ValueEquals(pet))
            .Select(x=>x.TryGetProperty("id",out var id) && id.ValueKind==JsonValueKind.String?id.GetString():"")
            .OfType<string>().Where(MediaId).Distinct().ToArray();
    }
    async Task<AvatarImage?> Thumbnail(string id,CancellationToken ct)
    {
        if(!MediaId(id))return null;
        try
        {
            var data=await (fixture??http).GetByteArrayAsync(Site.AlbumUrl+"photos/"+id+".thumb.jpg",ct).ConfigureAwait(false);
            if(ImageOK(data))return new(id,data);
        }
        catch(Exception) when(!ct.IsCancellationRequested){}
        return null;
    }
    internal async Task<AvatarResult> ChooseAvatar(Pet p,AvatarPair old,DateOnly date,bool rotate,CancellationToken ct)
    {
        if(!Valid(p) || old.Pet!=p.Id)throw new InvalidDataException();
        string[] ids;
        try
        {
            var data=await (fixture??http).GetByteArrayAsync(Site.AlbumUrl+"catalogue",ct).ConfigureAwait(false);
            ids=Images(data,p.Id);
        }
        catch(Exception) when(!ct.IsCancellationRequested)
        {
            if(rotate && old.Spare!=null && old.Spare.Id!=old.Current?.Id)
                return new(new(p.Id,date,old.Spare,old.Current),"离线也能换，用了缓存照片。");
            return new(old,"暂时连不上相册，先用现在的头像。",true);
        }
        if(ids.Length==0)return new(new(p.Id,date),"还没有公开照片，先用默认头像。");
        // Discard withdrawn media on the first successful refresh, even if a new download fails.
        var current=ids.Contains(old.Current?.Id)?old.Current:null;
        var spare=ids.Contains(old.Spare?.Id)?old.Spare:null;
        if(!rotate && current!=null)return new(old with {Spare=spare},"已保留当前头像。");
        Random.Shared.Shuffle(ids);
        var alternatives=ids.Where(id=>id!=current?.Id).Take(3);
        AvatarImage? next=null;
        foreach(var id in alternatives)
        {
            ct.ThrowIfCancellationRequested();
            next=id==spare?.Id?spare:await Thumbnail(id,ct).ConfigureAwait(false);
            if(next!=null)break;
        }
        next??=spare;
        if(next==null && ids.Length==1 && current!=null)
            return new(new(p.Id,date,current),"目前只有这一张公开照片。");
        if(next==null)return new(new(p.Id,old.Day,current),"照片加载失败，稍后再试试。",true);
        var backup=current;
        if(backup==null && ids.Length>1)
            backup=await Thumbnail(ids.First(id=>id!=next.Id),ct).ConfigureAwait(false);
        return new(new(p.Id,date,next,backup),"换好啦！这是我的另一面。");
    }
}

internal sealed partial class Companion
{
    AvatarPair? face;
    CancellationTokenSource? faceRequest;
    NativeMenuItem? dailyItem;
    Button? dailyButton;
    bool retryFace,avatarReady,manualPending;
    void DrawFace(Pet p)
    {
        var old=art.Photo;
        art.Photo=PublicFiles.Decode(face?.Current)??album.Photo(p);
        old?.Dispose();art.InvalidateVisual();
    }
    void SetupAvatars()
    {
        Add("随机换头像",ShuffleAvatar);
        dailyItem=Add("",ToggleDaily);
        DailyLabel();
    }
    void DailyLabel()
    {
        if(dailyItem!=null)dailyItem.Header=settings.DailyAvatar?"关闭每日零点换头像":"开启每日零点换头像";
        if(dailyButton!=null)dailyButton.Content=settings.DailyAvatar?"零点换图 · 开":"零点换图 · 关";
    }
    Button DailyControl()
    {
        dailyButton=Pill("",ToggleDaily);
        dailyButton.MinHeight=26;dailyButton.Padding=new Thickness(10,2);dailyButton.Margin=new Thickness(0,0,8,0);
        DailyLabel();return dailyButton;
    }
    void ToggleDaily()
    {
        settings.DailyAvatar=!settings.DailyAvatar;
        if(!settings.DailyAvatar){faceRequest?.Cancel();retryFace=false;}
        DailyLabel();Save();
        if(reply!=null)reply.Text=settings.DailyAvatar?"以后每天本地零点换一张。":"保留这张，随时可以手动换。";
    }
    void ShuffleAvatar()=>_ = RefreshAvatar(true);
    void SyncAvatar(bool validate=false)
    {
        if(!avatarReady || !settings.Enabled || face==null || faceRequest!=null)return;
        if((settings.DailyAvatar && (face.Day!=book.activeDate || retryFace)) || (validate && face.Current!=null))
            _ = RefreshAvatar(false);
    }
    async Task RefreshAvatar(bool manual)
    {
        if(closed || !settings.Enabled || face==null || (manual && manualPending && faceRequest!=null))return;
        var pet=pets.FirstOrDefault(p=>p.Id==settings.Pet);
        if(pet==null || face.Pet!=pet.Id)return;
        faceRequest?.Cancel();
        using var request=CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        faceRequest=request;manualPending=manual;
        var today=LocalDay.GetLocalDateKey(clock.GetLocalNow());
        if(manual && reply!=null)reply.Text="正在翻我的公开相册…";
        try
        {
            var rotate=manual || (settings.DailyAvatar && face.Day!=today);
            var result=await album.ChooseAvatar(pet,face,today,rotate,request.Token);
            if(closed || request.IsCancellationRequested || settings.Pet!=pet.Id)return;
            retryFace=result.Retry;
            if(!manual && result.Pair==face)return;
            face=result.Pair;
            bool stored=album.SaveAvatar(pet,face);
            DrawFace(pet);
            if(manual && reply!=null)reply.Text=stored?result.Message:"本次头像未能保存到本机。";
            if(manual && art.Running && face.Current!=null && !result.Retry)art.Pat();
        }
        catch(OperationCanceledException) when(request.IsCancellationRequested){}
        catch{retryFace=true;if(manual && reply!=null)reply.Text="暂时换不了，稍后再试试。";}
        finally{if(faceRequest==request)faceRequest=null;}
    }
}
