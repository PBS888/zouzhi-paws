using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Avalonia.Media.Imaging;
using SkiaSharp;

namespace ZouzhiPaws;

internal sealed record Site(string BaseUrl,string AlbumUrl,string QrTarget);
internal sealed record Pet(string name,string photo,string bio,string album)
{
    [JsonIgnore] internal string Id => album.Split('=').Last();
    [JsonIgnore] internal string Name => name;
    [JsonIgnore] internal string Growth => bio;
}
internal sealed record Campaign(string id, string code, string reward);
internal sealed record Manifest(string version,string notes,Dictionary<string,string> downloads);

internal sealed partial class PublicFiles(string root, HttpClient? fixture = null)
{
    static readonly HttpClient http = new(new HttpClientHandler
        { AllowAutoRedirect=false, UseCookies=false, UseDefaultCredentials=false })
        { Timeout=TimeSpan.FromSeconds(8), MaxResponseContentBufferSize=1024*1024 };
    static readonly JsonSerializerOptions strict = new()
        { UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow, MaxDepth=5 };
    internal static byte[] Resource(string key)
    {
        using var src=Assembly.GetExecutingAssembly().GetManifestResourceStream(key)
            ?? throw new InvalidDataException(key);
        using var dst=new MemoryStream();
        src.CopyTo(dst);return dst.ToArray();
    }
    internal static readonly Site Site=JsonSerializer.Deserialize<Site>(Resource("site.json"),strict)!;

    internal T Read<T>(string key,T fallback)
    {
        try {return JsonSerializer.Deserialize<T>(File.ReadAllBytes(Path.Combine(root,key)),strict) ?? fallback;}
        catch {return fallback;}
    }
    internal bool Write(string key,byte[] bytes)
    {
        try
        {
            Directory.CreateDirectory(root);
            var file=Path.Combine(root,key);
            File.WriteAllBytes(file+".tmp",bytes);
            File.Move(file+".tmp",file,true);
            return true;
        }
        catch { return false; }
    }
    static bool Word(string? s,int max)=>!string.IsNullOrWhiteSpace(s) && s.Length<=max &&
        !Regex.IsMatch(s,@"[\p{C}<>@\\/]|(?:\d[\s-]*){7,}");
    static bool PhotoName(string? name)=>name!=null &&
        Regex.IsMatch(name,@"\A[a-z0-9_-]{1,56}\.jpg\z");
    internal static bool Valid(Pet p)=>p!=null && Word(p.name,14) && Word(p.bio,32)
        && (p.photo=="" || PhotoName(p.photo)) && p.album!=null && p.album.StartsWith(Site.AlbumUrl+"?pet=",StringComparison.Ordinal)
        && Regex.IsMatch(p.album[Site.AlbumUrl.Length..],@"\A\?pet=[a-f0-9]{32}\z");
    internal static bool Roster(List<Pet> list)=>list is {Count:>0 and <=200} &&
        list.All(Valid) && list.DistinctBy(p=>p.Id).Count()==list.Count;
    internal static bool Offer(Campaign c)=>c!=null && Word(c.id,24) && Word(c.code,32) && c.reward=="桃花岛";
    internal static bool Release(Manifest m)=>m!=null && Version.TryParse(m.version,out _) &&
        m.notes is {Length:>0 and <=256} && m.downloads is {Count:3} &&
        new[]{"win-x64","osx-x64","osx-arm64"}.All(k=>m.downloads.TryGetValue(k,out var value) &&
            value!=null && (Regex.IsMatch(value,@"\Adownloads/[A-Za-z0-9_-]+\.(exe|zip)\z") ||
            (Uri.TryCreate(value,UriKind.Absolute,out var uri) && uri.Scheme=="https" && uri.IsDefaultPort &&
             uri.UserInfo=="" && !uri.IsLoopback)));
    // Ignore the legacy photo-only catalogue when upgrading.
    static string CacheKey(string file)=>file=="pets.json"?"roster-v2.json":file;
    internal T Offline<T>(string file,Func<T,bool> valid)
    {
        var builtIn=JsonSerializer.Deserialize<T>(Resource(file),strict)!;
        var cached=Read(CacheKey(file),builtIn);
        if(valid(cached)) return cached;
        if(valid(builtIn)) return builtIn;
        throw new InvalidDataException(file);
    }
    async Task<byte[]> Get(string file,CancellationToken ct)
    {
        if (file is not ("latest.json" or "campaign.json" or "pets.json") &&
            !(file.StartsWith("photos/",StringComparison.Ordinal) && PhotoName(file[7..])))
            throw new InvalidDataException();
        return await (fixture??http).GetByteArrayAsync(Site.BaseUrl+file,ct).ConfigureAwait(false);
    }
    internal async Task<T> Load<T>(string file,Func<T,bool> valid,CancellationToken ct)
    {
        var bytes=await Get(file,ct).ConfigureAwait(false);
        var result=JsonSerializer.Deserialize<T>(bytes,strict)!;
        if(result==null || !valid(result)) throw new InvalidDataException();
        if(file!="latest.json") Write(CacheKey(file),JsonSerializer.SerializeToUtf8Bytes(result));
        return result;
    }
    static bool ImageOK(byte[] data)
    {
        if(data.Length is <32 or >1048576 || data[0]!=255 || data[1]!=216) return false;
        using var codec=SKCodec.Create(new MemoryStream(data));
        return codec!=null && codec.Info.Width is >0 and <=2048 && codec.Info.Height is >0 and <=2048;
    }
    internal async Task Cache(Pet pet,CancellationToken ct)
    {
        if(!Valid(pet) || pet.photo=="")return;
        var key=pet.photo;
        try
        {
            var file=Path.Combine(root,key);
            if(File.Exists(file) && ImageOK(await File.ReadAllBytesAsync(file,ct).ConfigureAwait(false)))return;
            var data=await Get("photos/"+key,ct).ConfigureAwait(false);
            if(ImageOK(data)) Write(key,data);
        }
        catch (Exception) when(!ct.IsCancellationRequested) { }
    }
    internal Bitmap? Photo(Pet p)
    {
        if(!Valid(p) || p.photo=="")return null;
        foreach(var disk in new[]{true,false})
        {
            try
            {
                var file=Path.Combine(root,p.photo);
                if(disk && !File.Exists(file))continue;
                var data=disk?File.ReadAllBytes(file):Resource(p.photo);
                if(!ImageOK(data))continue;
                return Portrait.DecodePortrait(data);
            }
            catch { }
        }
        return null;
    }
}
