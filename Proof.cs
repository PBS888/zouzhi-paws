using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using System.Text;
using System.Text.Json;
using System.Net;

namespace ZouzhiPaws;
// Generate test photos locally so the suite runs without downloading personal media.
internal static class SamplePhoto
{
    internal static byte[] Create(bool alternate = false)
    {
        using var bitmap = new SkiaSharp.SKBitmap(96, 128);
        bitmap.Erase(alternate ? SkiaSharp.SKColors.SeaGreen : SkiaSharp.SKColors.Coral);
        using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Jpeg, 90);
        return data.ToArray();
    }
}

internal sealed class MockStatic:HttpMessageHandler
{
    internal string? VersionText;
    internal int Updates;
    internal bool Offline;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken ct)
    {
        if(Offline)throw new HttpRequestException();
        var url=r.RequestUri!.AbsoluteUri;
        if(r.Method!=HttpMethod.Get || r.Headers.Any() || !url.StartsWith(PublicFiles.Site.BaseUrl))
            throw new Exception("unexpected request");
        string name=url[PublicFiles.Site.BaseUrl.Length..];
        if(name=="latest.json")Updates++;
        var bytes=name=="latest.json"?Encoding.UTF8.GetBytes(VersionText!):name.StartsWith("photos/",StringComparison.Ordinal)?SamplePhoto.Create():PublicFiles.Resource(name);
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(bytes)});
    }
}
internal sealed class AvatarFixture(string pet,string other):HttpMessageHandler
{
    internal const string A="11111111111111111111111111111111", B="22222222222222222222222222222222";
    internal bool Offline,Slow;
    internal int Count=2;
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken ct)
    {
        if(Offline)throw new HttpRequestException();
        if(Slow)await Task.Delay(60,ct);
        string url=r.RequestUri!.AbsoluteUri;
        if(r.Method!=HttpMethod.Get || r.Headers.Any() || !url.StartsWith(PublicFiles.Site.AlbumUrl))
            throw new Exception("nonpublic request");
        var photos=new[]{A,B}.Take(Count).Select(id=>new{id,pet_id=pet,kind="image"}).ToList();
        photos.Add(new{id=A,pet_id=other,kind="video"});
        photos.Add(new{id="../x",pet_id=pet,kind="image"});
        photos.Add(new{id="33333333333333333333333333333333",pet_id=pet,kind="video"});
        byte[] data=url[PublicFiles.Site.AlbumUrl.Length..] switch
        {
            "catalogue"=>JsonSerializer.SerializeToUtf8Bytes(new{photos,owner_name="private",public_caption="ignore"}),
            "photos/"+A+".thumb.jpg"=>SamplePhoto.Create(),
            "photos/"+B+".thumb.jpg"=>SamplePhoto.Create(true),
            _=>throw new Exception("invalid media")
        };
        return new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(data)};
    }
}
public class ClipboardProbe : System.Reflection.DispatchProxy
{
    internal bool Written;
    protected override object? Invoke(System.Reflection.MethodInfo? method,object?[]? args)
    {
        if(method?.Name is "SetDataAsync" or "SetBitmapAsync")Written=true;
        else if(method?.Name!="FlushAsync")throw new Exception("unexpected clipboard operation "+method?.Name);
        return method.ReturnType==typeof(Task<bool>)?Task.FromResult(true):Task.CompletedTask;
    }
}
internal static class Proof
{
    internal static async Task Run(IClassicDesktopStyleApplicationLifetime d)
    {
        var dest=AppContext.BaseDirectory;
        try
        {
            var path=Directory.CreateTempSubdirectory("TravelTests").FullName;
            using(var pet=new Companion(new NativeMenu(),path,true))
            {
                if(Environment.GetCommandLineArgs().Contains("--save-check"))
                {
                    await Task.Delay(300);
                    using var card=pet.MakeCard();
                    var saved=await pet.SaveCard(card);
                    File.WriteAllText(Path.Combine(dest,"save-result.txt"),saved?"saved":"cancelled");
                    d.Shutdown(0);return;
                }
                await pet.Verify(dest,path);
            }
            File.WriteAllText(Path.Combine(dest,"result.txt"),"PASS: favorite key, 104 keycaps, round portraits, aspect fit, 24 pets, 4 pages, Tianluo default, search, daily avatars, offline swap, cancellation, 4 zones, midnight, restart, recovery, 3 unlocks, code, cards, preview, controls, sanitized feed, offline, version, rest hints.");
            d.Shutdown(0);
        }catch(Exception ex){File.WriteAllText(Path.Combine(dest,"result.txt"),ex.ToString());d.Shutdown(1);}
    }
}
internal sealed partial class Companion
{
    sealed class FakeTime:TimeProvider
    {
        internal DateTimeOffset now=new(2026,12,23,23,59,59,TimeSpan.FromHours(8));
        public override TimeZoneInfo LocalTimeZone{get;}=TimeZoneInfo.CreateCustomTimeZone("test",TimeSpan.FromHours(8),"east","east");
        public override DateTimeOffset GetUtcNow()=>now.ToUniversalTime();
    }
    async Task VerifyAvatars(string path)
    {
        static void Check(bool ok,string what){if(!ok)throw new Exception("avatar "+what);}
        async Task Done()
        {
            for(int i=0;i<100 && faceRequest!=null;i++)await Task.Delay(15);
            Check(faceRequest==null,"request");
        }
        var pet=pets[0];var other=pets[1];
        var time=new FakeTime();clock=time;CheckCalendar();
        var handler=new AvatarFixture(pet.Id,other.Id);
        using var client=new HttpClient(handler);
        album=new PublicFiles(path,client);
        Select(pet);avatarReady=true;
        var shuffle=quick!.GetVisualDescendants().OfType<Button>().Single(b=>b.Content?.ToString()=="随机换头像");
        shuffle.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));await Done();
        Check(face!.Current!=null && face.Spare!=null && face.Current.Id!=face.Spare.Id,"button and spare");
        var first=face.Current!.Id;
        var disk=new PublicFiles(path,client).RestoreAvatar(pet);
        Check(disk.Current?.Id==first && disk.Day==book.activeDate,"disk");
        var file=File.ReadAllText(Path.Combine(path,"avatar-"+pet.Id+".json"));
        Check(!file.Contains("owner_name") && !file.Contains("public_caption") && !file.Contains(other.Id),"data minimization");
        SyncAvatar();await Done();Check(face.Current?.Id==first,"same day");
        time.now=time.now.AddSeconds(1);CheckCalendar();await Done();
        var second=face.Current!.Id;Check(second!=first && face.Day.Day==24,"midnight");
        time.now=time.now.AddHours(8);CheckCalendar();await Done();Check(face.Current.Id==second,"08:00");
        handler.Offline=true;
        time.now=time.now.AddDays(2);OnBeat(new(Zone.Left,true));await Done();
        Check(face.Current.Id==first && face.Day==book.activeDate,"wake offline");
        ToggleDaily();time.now=time.now.AddDays(1);CheckCalendar();await Done();
        Check(face.Current.Id==first,"daily off");
        await RefreshAvatar(true);Check(face.Current.Id==second,"manual offline");
        ToggleDaily();handler.Offline=false;
        handler.Slow=true;
        var pending=RefreshAvatar(true);
        Select(other);await pending;await Done();
        Check(face!.Pet==other.Id && face.Current==null,"switch during download");
        handler.Slow=false;handler.Count=1;
        Select(pet);await Done();await RefreshAvatar(true);
        Check(face!.Current?.Id==AvatarFixture.A && face.Spare==null,"one");
        handler.Count=0;await RefreshAvatar(true);
        Check(face!.Current==null && face.Spare==null && art.Photo!=null,"withdrawn");
        avatarReady=false;
        if(Environment.GetCommandLineArgs().Contains("--live-album"))
        {
            var live=new PublicFiles(path);
            var pair=(await live.ChooseAvatar(pet,new(pet.Id,default),book.activeDate,true,default)).Pair;
            using var one=PublicFiles.Decode(pair.Current);
            using var two=PublicFiles.Decode(pair.Spare);
            Check(one!=null && two!=null && pair.Current!.Id!=pair.Spare!.Id,"live public thumbnails");
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"album-result.txt"),"PASS: two different public thumbnails decoded");
        }
    }
    static void VerifyPaint()
    {
        var portrait=new Portrait{Override=1200};
        var size=new Size(260,192);
        portrait.Measure(size);portrait.Arrange(new Rect(size));
        using var frame=new RenderTargetBitmap(new PixelSize(520,384),new Vector(192,192));
        int stride=520*4;
        var pixel=System.Runtime.InteropServices.Marshal.AllocHGlobal(stride*384);
        try{
            foreach(var cap in Keybed.Caps)
            {
                portrait.Light(cap.Bounds);
                frame.Render(portrait);
                frame.CopyPixels(new PixelRect(0,0,520,384),pixel,stride*384,stride);
                foreach(var other in Keybed.Caps)
                {
                    var b=other.Bounds;
                    int orange=0, ink=0;
                    for(int y=(int)Math.Ceiling((b.Y+1)*2); y<(int)((b.Bottom+.6)*2); y++)
                    for(int x=(int)Math.Ceiling((b.X+.4)*2); x<(int)((b.Right-.4)*2); x++){
                        int color=System.Runtime.InteropServices.Marshal.ReadInt32(pixel,y*stride+x*4)&0xffffff;
                        if(color is 0xff9b32 or 0x329bff)orange++;
                        if(((color>>8)&255)<132) ink++;
                    }
                    if ((orange>0)!=(b==cap.Bounds)) throw new Exception("keycap paint mismatch");
                    if (ink==0) throw new Exception("missing legend "+other.Name);
                }
            }
        }finally{System.Runtime.InteropServices.Marshal.FreeHGlobal(pixel);}
    }
    internal async Task Verify(string dest,string path)
    {
        void Assert(bool value,string part){if(!value)throw new Exception(part);}
        void Image(Control control,string file,int scale=1)
        {
            using var bmp=new RenderTargetBitmap(new((int)control.Bounds.Width*scale,(int)control.Bounds.Height*scale),new(96*scale,96*scale));
            bmp.Render(control);bmp.Save(Path.Combine(dest,file+".png"),new PngBitmapEncoderOptions());
        }
        // Synthetic preview only. All frames use the same drawing code as the desktop.
        if(Environment.GetCommandLineArgs().Contains("--demo"))
        {
            var demo = new Portrait{TopSpace=48,PetName="不梨",Skin=0};
            demo.Measure(new Size(260,240)); demo.Arrange(new Rect(0,0,260,240));
            (Zone zone, int cap)[] pattern =
            [
                (Zone.Left,32),(Zone.Right,36),(Zone.Left,18),(Zone.Right,24),
                (Zone.Space,57),(Zone.Left,31),(Zone.Right,37),(Zone.Left,20),
                (Zone.Right,23),(Zone.Left,33),(Zone.Right,38),(Zone.Enter,28)
            ];
            for(int frame=0; frame<100; frame++)
            {
                long time = 2000 + frame*50;
                int tick = frame-4;
                demo.Override=time;
                if(tick>=0 && tick<72 && tick%4==0)
                {
                    var hit = pattern[(tick/4)%pattern.Length];
                    demo.State.Tap(new(hit.zone,true),time);
                    demo.Light(Keybed.Windows(hit.cap));
                }
                if(frame==78) demo.Pat();
                Image(demo,$"preview-{frame:D3}",2);
            }
        }
        Assert(pets.Count>=6 && pets.All(PublicFiles.Valid),"offline");
        var caps = Keybed.Caps;
        if (caps.Length != 104 || caps.Select(c=>c.Bounds).Distinct().Count()!=104) throw new Exception("geometry");
        art.Override=900;
        foreach (var cap in caps) {
            Flash(cap.Bounds);
            if(caps.Count(c=>c.Bounds==art.LightAt(900))!=1 || art.LightAt(900)!=cap.Bounds)throw new Exception("exclusive light");
        }
        if(art.LightAt(1070)!=default || Keybed.Windows(30)==Keybed.Windows(31) ||
            Keybed.Windows(28)==Keybed.Windows(28,true) || Keybed.Windows(72)==Keybed.Windows(72,true) ||
            Keybed.Windows(30)!=Keybed.Mac(0) || Keybed.Windows(57)!=Keybed.Mac(49) ||
            Keybed.Windows(255)!=default)throw new Exception("projection");
        VerifyPaint();
        settings.HideKeyLight=true;Flash(Keybed.Caps[0].Bounds);
        Assert(art.LightAt(900)==default && book.knocks==0,"hidden lamp");
        settings.HideKeyLight=false;art.Override=-1;
        Assert(pets.Count==24 && pets.Count(p=>p.photo=="")==2,"roster");
        Assert(pets[0].Id==DefaultPetId && settings.Pet==DefaultPetId && art.PetName=="田螺","new user");
        var reordered=DefaultFirst([..pets.Skip(1),pets[0]]);
        Assert(reordered.SequenceEqual(pets) && PreferredPet(reordered,"removed")==pets[0],"refresh and stale preference");
        Assert(PreferredPet(reordered,pets[3].Id)==pets[3],"explicit selection");
        var without=DefaultFirst(pets.Skip(1).ToList());
        Assert(PreferredPet(without,DefaultPetId)==pets[1],"absent default");
        foreach(var item in pets.Where(p=>p.photo!=""))
            Assert(album.Write(item.photo,SamplePhoto.Create()),"seed local test image");
        foreach(var pet in pets)
        {
            Select(pet);
            Assert(art.PetName==pet.Name && (art.Photo==null)==(pet.photo==""),"offline selection");
        }
        Select(pets[0]);
        album.Write("pets.json",JsonSerializer.SerializeToUtf8Bytes(pets.Take(12)));
        Assert(album.Offline<List<Pet>>("pets.json",PublicFiles.Roster).Count==24,"upgrade");
        Pick();await Task.Delay(220);
        Button[] Buttons()=>picker!.GetVisualDescendants().OfType<Button>().ToArray();
        var seen=new HashSet<string>();
        for(int page=1;page<=4;page++)
        {
            var tiles=Buttons().Where(b=>b.Tag is string).ToList();
            Assert(tiles.Count==6 && tiles.All(b=>seen.Add((string)b.Tag!)),"unique page");
            var next=Buttons().Single(b=>b.Name=="Next");
            Assert(next.IsEnabled==(page<4),"last page");
            if(page==1){Assert(Equals(tiles[0].Tag,DefaultPetId),"first tile");Image(picker!,"picker");}
            if(page<4){next.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));await Task.Delay(130);}
        }
        Assert(seen.SetEquals(pets.Select(p=>p.Id)),"paging");
        picker!.GetVisualDescendants().OfType<TextBox>().Single().Text="panda";
        await Task.Delay(150);
        Assert(Buttons().Single(b=>b.Tag is string).Tag!.Equals(pets.Single(p=>p.name=="panda").Id),"search");
        picker!.Close();
        Assert(!PublicFiles.Valid(pets[0] with {photo="../private.jpg"}) && !PublicFiles.Valid(pets[0] with {album="https://example.org/"}),"unsafe resource");
        var transport=new MockStatic{VersionText="""{"version":"1.2.3","notes":"蓝天","downloads":{"win-x64":"downloads/a.exe","osx-x64":"downloads/b.zip","osx-arm64":"downloads/c.zip"}}"""};
        using var fake=new HttpClient(transport);
        album=new PublicFiles(path,fake);
        await News();Assert(transport.Updates==1 && newer?.version=="1.2.3","update");
        var all=await album.Load<List<Pet>>("pets.json",PublicFiles.Roster,default);
        File.Delete(Path.Combine(path,all[0].photo));
        await album.Cache(all[0],default);
        transport.Offline=true;
        Assert(File.Exists(Path.Combine(path,all[0].photo)) && album.Offline<List<Pet>>("pets.json",PublicFiles.Roster).SequenceEqual(pets),"cache");
        var test=new FakeTime();clock=test;
        test.now=test.now.AddDays(-1);CheckCalendar(); // isolate the earlier keycap paint test
        test.now=test.now.AddDays(1);CheckCalendar();
        foreach(Zone z in Enum.GetValues<Zone>()){OnBeat(new(z,true));OnBeat(new(z,false));}
        Assert(book.knocks==4,"four zones");
        Flash(Keybed.Windows(30)); Flash(Keybed.Mac(0)); Flash(Keybed.Windows(31)); Flash(default);
        Assert(FavoriteKey=="A · 2 次","physical key across layouts");
        settings.PauseFavorites=true; Flash(Keybed.Windows(30));
        Assert(FavoriteKey=="已关闭","paused");
        settings.PauseFavorites=false; settings.HideKeyLight=true; Flash(Keybed.Windows(30));
        settings.HideKeyLight=false;
        Assert(FavoriteKey=="A · 2 次","hidden key");
        Assert(!JsonSerializer.Serialize(book).Contains("zones") && !JsonSerializer.Serialize(book).Contains("lights"),"totals only");
        album.Write("day.json",JsonSerializer.SerializeToUtf8Bytes(book));
        book=album.Read("day.json",new Daybook());
        Assert(!book.Advance(test.now) && book.knocks==4,"same day restart");
        test.now=test.now.AddSeconds(1);CheckCalendar();
        Assert(book.knocks==0 && FavoriteKey=="暂无" && book.activeDate.Day==24,"midnight");
        OnBeat(new(Zone.Space,true));test.now=test.now.AddHours(8);CheckCalendar();Assert(book.knocks==1,"8am");
        test.now=test.now.AddDays(1);Flash(Keybed.Windows(57));OnBeat(new(Zone.Space,true));Assert(book.knocks==1 && FavoriteKey=="空格 · 1 次","wake");
        test.now=test.now.AddDays(1);CheckCalendar();Assert(!book.Advance(test.now),"restart");
        Select(pets[0]);
        foreach(int tier in new[]{0,1,2,3})
        {
            if(tier>0)
            {
                Assert(!CanWear(tier),"locked");
                book.knocks=Travel.Milestones[tier]-1;
                OnBeat(new(Zone.Right,true));
                Assert(art.Skin==tier && CanWear(tier),"unlock");
            }
            using var card=MakeCard();
            card.Save(Path.Combine(dest,"card"+tier+".png"),new PngBitmapEncoderOptions());
            if(tier==2)
            {
                var proxy=System.Reflection.DispatchProxy.Create<Avalonia.Input.Platform.IClipboard,ClipboardProbe>();
                await WritePicture(proxy,card);
                Assert(((ClipboardProbe)proxy).Written,"clipboard write");
            }
        }
        Assert(!Redeem("invalid") && Redeem(campaign.code) && art.Skin==4,"gift");
        test.now=test.now.AddDays(1);CheckCalendar();
        Assert(CanWear(4)&&!CanWear(1)&&!CanWear(3),"daily expiration");
        art.Bubble=null;Evening(test.now.AddHours(10));Assert(art.Bubble==null,"opt out");
        settings.TravelNotes=true;Evening(test.now.AddHours(10));Assert(art.Bubble!=null && links,"opt in");
        art.Bubble=null;settings.TravelNotes=false;
        for(int i=0;i<5;i++)
        {
            using var avatar=album.Photo(pets[i]);
            Assert(avatar!=null,"offline avatar");
            var a=new Portrait{Skin=i,Photo=avatar,Override=1000};
            a.Measure(new Size(260,192));a.Arrange(new Rect(0,0,260,192));
            Image(a,"pet"+i,3);
            if(i==0)
            {
                a.State.Tap(new(Zone.Left,true),1000);a.Override=1050;a.Light(Keybed.Windows(30));Image(a,"tapL",3);
                a.State.Tap(new(Zone.Right,true),1300);a.Override=1350;a.Light(Keybed.Windows(36));Image(a,"tapR",3);
            }
        }
        foreach(var size in new[]{new Size(900,1600),new Size(1600,900),new Size(900,900)})
        {
            var area=new Rect(48,-31,164,142);
            var fit=Portrait.FitPhoto(size,area);
            Assert(fit.Width<=area.Width+.01 && fit.Height<=area.Height+.01 && Math.Abs(fit.Width/fit.Height-size.Width/size.Height)<.0001,"landscape or portrait");
        }
        for(int i=0;i<pets.Count;i++)
        {
            var pet=pets[i];
            using var photo=album.Photo(pet);
            var a=new Portrait{TopSpace=48,Photo=photo,PetName=pet.Name,PandaIllustration=pet.Name=="panda",Skin=i<5?i:0,Override=1200};
            a.Measure(new Size(260,240));a.Arrange(new Rect(0,0,260,240));
            var box=a.PhotoBox();
            Assert(box.Width==box.Height && box.Y+a.TopSpace>14 && box.Bottom<=112,"round photo");
            if(photo!=null)
            {
                Assert(a.HitAt(130,60) && !a.HitAt(2,2) && !a.HitAt(55,16) && a.HitAt(61,16),"head hit");
                var crop=Portrait.SourceBox(photo);
                Assert(crop.Width>0 && crop.Width==crop.Height && !Portrait.HasFocus(photo),"fallback crop");
            }
            Image(a,"large"+i,2);
        }
        ShowQuick(false);await Task.Delay(180);
        Image(quick!,"panel");
        TravelPanel();await Task.Delay(200);Image(trip!,"trip");trip!.Close();
        Ask();await Task.Delay(180);Image(info!,"privacy");info!.Close();
        if(quick==null){ShowQuick(false);await Task.Delay(150);}
        await VerifyAvatars(path);
    }
}
