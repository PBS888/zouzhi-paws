using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using System.Globalization;
using System.Text;
namespace ZouzhiPaws;

internal static class Postcard
{
    internal static RenderTargetBitmap Render(Pet pet,Bitmap? photo,Daybook today,int theme)
    {
        var img=new RenderTargetBitmap(new PixelSize(1080,1440),new Vector(96,96));
        using var c=img.CreateDrawingContext();
        using var scale=c.PushTransform(Matrix.CreateScale(2,2));
        static IBrush B(string hex)=>Brush.Parse("#"+hex);
        void R(string col,double x,double y,double w,double h,double r=0)=>c.DrawRectangle(B(col),null,new Rect(x,y,w,h),r,r);
        void O(string col,double x,double y,double w,double h)=>c.DrawEllipse(B(col),null,new(x,y),w,h);
        void Path(string col,string s)=>c.DrawGeometry(B(col),null,StreamGeometry.Parse(s));
        void T(string s,double x,double y,double size,string col,bool bold=false,double limit=500)
        {
            var face=new Typeface("Microsoft YaHei UI, PingFang SC, Arial, sans-serif",FontStyle.Normal,bold?FontWeight.Bold:FontWeight.Normal);
            var line=new FormattedText(s,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,face,size,B(col));
            var ratio=Math.Min(1,limit/Math.Max(1,line.Width));
            using var tx=c.PushTransform(Matrix.CreateScale(ratio,ratio)*Matrix.CreateTranslation(x,y));
            c.DrawText(line,default);
        }
        const string ink="193F37",paper="FFF9E9",orange="C14B2C";
        string[] sky=["C4DEDD","D9E4B7","B9E4E6","F8CC99","F1CECE"];
        string[] mid=["86ABB0","8AAB73","6FA4AC","CC8567","C98A96"];
        string[] near=["35685F","497752","28727B","904B39","904C62"];
        R(paper,0,0,540,720);
        T("走之旅行",29,18,19,ink,true);T("ZOUZHI   /   TRAVEL CLUB",128,26,10,ink,true);
        T(today.activeDate.ToString("yyyy . MM . dd",CultureInfo.InvariantCulture),389,21,16,ink,true);
        R(sky[theme],24,60,492,338,6);
        O("FFEDB4",119,170,68,68);
        Path(mid[theme],"M24,290 L105,184 144,218 217,120 355,257 411,210 516,267 516,398 24,398 Z");
        Path(paper,"M155,204 L217,120 277,180 230,161 222,187 200,160 Z");
        Path(near[theme],"M24,304 Q106,249 185,298 Q267,339 337,276 L516,232 516,398 24,398 Z");
        Path(ink,"M24,352 Q135,286 272,367 Q358,399 516,314 L516,398 24,398 Z");
        for(int i=0;i<11;i++)
        {
            double x=38+i*20,h=29+19*(1+Math.Sin(i*1.9)),y=348+14*Math.Cos(i*.7);
            using var tree=c.PushTransform(Matrix.CreateScale(h/54,h/54)*Matrix.CreateTranslation(x,y));
            Path(ink,"M-12,0 L-6,-18 -10,-18 -4,-35 -7,-35 0,-54 7,-35 4,-35 10,-18 6,-18 12,0 Z");
        }
        T("BOARDING PASS    /    0"+(theme+1),42,80,11,ink,true);
        R(ink,43,206,68,27,13);
        T("下一站",55,209,15,paper,true);
        T(Travel.Names[theme],42,233,35,ink,true,192);
        using(c.PushTransform(Matrix.CreateRotation(.079,new Point(370,220))))
        {
            R("40304737",258,105,219,263,3);
            R("FFFEF9",254,99,219,263,3);
            R("F6DFC1",265,110,197,197);
            if(photo!=null)
            {
                var fit=Portrait.FitPhoto(photo.Size,new Rect(265,110,197,197));
                using var quality=c.PushRenderOptions(new RenderOptions{BitmapInterpolationMode=BitmapInterpolationMode.HighQuality});
                c.DrawImage(photo,fit);
            }
            else
            {
                if(pet.name=="panda")
                {
                    O(ink,313,160,26,26);O(ink,411,160,26,26);O("F3ECE2",362,211,75,66);
                    O(ink,333,205,17,15);O(ink,391,205,17,15);
                    O(paper,330,202,4,4);O(paper,388,202,4,4);O(ink,362,223,8,6);
                }
                else
                {
                    O("E7985C",319,167,29,36);O("E7985C",406,167,29,36);O("F2AC74",362,211,75,66);
                    O(ink,333,205,6,9);O(ink,391,205,6,9);O(paper,362,232,27,18);O(ink,362,223,8,6);
                }
            }
            T("旅伴  /  "+pet.name,269,318,17,ink,true,177);
            T("♥",437,318,18,orange);
            R("CCEFBC76",319,87,88,23);
        }
        T("今日搬砖攒旅费",31,416,24,ink,true);
        T("DAILY    /    TICKET",398,426,11,orange,true);
        T(today.knocks.ToString("N0",CultureInfo.InvariantCulture),27,449,70,ink,true,303);
        T("次敲击",353,481,22,ink,true);
        T("KEYSTROKES",353,512,10,ink,true);
        T("凭这张云端车票，和"+pet.name+"一起去"+Travel.Names[theme]+"。",32,543,16,ink,false,469);
        for(int i=0;i<48;i++)R("BAAC95",30+i*10,587,5,1.5);
        T("走之旅行 · 认真上班，也认真出发",31,610,18,ink,true,337);
        T(PublicFiles.Site.QrTarget=="album"?"扫码翻看神兽相册  ↗":"扫码领取你的桌宠  ↗",32,647,15,orange,true);
        T("纪念票   /   非现金奖励或真实车票",32,680,12,"6B7465");
        var qr=Encoding.ASCII.GetString(PublicFiles.Resource("qr.txt")).Trim().Split('\n');
        int n=qr.Length;
        int module=212/n;
        int startX=906-n*module/2,startY=1306-n*module/2;
        R("FFFFFF",startX/2d,startY/2d,n*module/2d,n*module/2d);
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            if(qr[y][x]=='1')R(ink,(startX+x*module)/2d,(startY+y*module)/2d,module/2d,module/2d);
        return img;
    }
}

internal sealed partial class Companion
{
    internal RenderTargetBitmap MakeCard()
    {
        CheckCalendar();
        var pet=pets.FirstOrDefault(p=>p.Id==settings.Pet)??pets[0];
        return Postcard.Render(pet,art.Photo,book,art.Skin);
    }
    internal static async Task WritePicture(IClipboard target,Bitmap image)
    {
        await target.SetBitmapAsync(image);
        await target.FlushAsync();
    }
    bool exporting;
    internal async Task<bool> SaveCard(Bitmap card)
    {
        var picker=window.StorageProvider;
        if(!picker.CanSave)throw new NotSupportedException();
        var options=new FilePickerSaveOptions
        {
            Title="另存为旅行明信片",
            SuggestedFileName=$"旅行明信片-{DateTime.Now:yyyyMMdd-HHmmssfff}.png",
            DefaultExtension="png",ShowOverwritePrompt=true,
            FileTypeChoices=[new FilePickerFileType("PNG 图片"){Patterns=["*.png"],MimeTypes=["image/png"],AppleUniformTypeIdentifiers=["public.png"]}]
        };
        using var selected=await picker.SaveFilePickerAsync(options);
        if(selected==null)return false;
        if(!selected.Name.EndsWith(".png",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
        using var encoded=new MemoryStream();
        card.Save(encoded,new PngBitmapEncoderOptions());
        encoded.Position=0;
        await using var stream=await selected.OpenWriteAsync();
        if(stream.CanSeek)stream.SetLength(0);
        await encoded.CopyToAsync(stream);
        return true;
    }
    async void Export(bool copy)
    {
        if(exporting)return;
        exporting=true;
        try
        {
            using var card=MakeCard();
            if(copy)
            {
                var clip=window.Clipboard??throw new InvalidOperationException();
                await WritePicture(clip,card);
                Note("明信片已复制",false);
            }
            else
            {
                CloseQuick();
                if(await SaveCard(card))Note("明信片已保存",false);
            }
        }
        catch(InvalidDataException){Note("请保留 .png 后缀",false);}
        catch {Note(copy?"复制失败，请尝试保存":"保存失败，请检查权限",false);}
        finally{exporting=false;}
    }
}
