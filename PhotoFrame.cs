using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace ZouzhiPaws;

internal sealed partial class Portrait
{
    // Percentages within the original thumbnail, diameter relative to the short side.
    // A new or replaced photo must never inherit the previous photo's framing.
    static readonly Dictionary<string,int[]> framing=JsonSerializer.Deserialize<Dictionary<string,int[]>>(
        PublicFiles.Resource("avatar-focus.json"))!;
    static readonly ConditionalWeakTable<Bitmap,int[]> focus=new();
    static readonly int[] fallback=[50,46,110];
    internal static Bitmap DecodePortrait(byte[] data)
    {
        using var src=new MemoryStream(data);
        var photo=Bitmap.DecodeToWidth(src,480);
        var key=Convert.ToHexString(SHA256.HashData(data).AsSpan(0,8));
        if(framing.TryGetValue(key,out var hint))focus.Add(photo,hint);
        return photo;
    }
    internal static Rect FitPhoto(Size source,Rect area)
    {
        var scale=Math.Min(area.Width/source.Width,area.Height/source.Height);
        var w=source.Width*scale;var h=source.Height*scale;
        return new(area.Center.X-w/2,area.Center.Y-h/2,w,h);
    }
    internal Rect PhotoBox()
    {
        var d=94+TopSpace;
        return new(130-d/2,111-d,d,d);
    }
#if PROOF
    internal static bool HasFocus(Bitmap photo)=>focus.TryGetValue(photo,out _);
#endif
    internal static Rect SourceBox(Bitmap photo)
    {
        if(!focus.TryGetValue(photo,out var hint))hint=fallback;
        var w=photo.Size.Width;var h=photo.Size.Height;
        var d=Math.Min(w,h)*hint[2]/100;
        // Permit a narrow overscan for subjects right against a source edge.
        var bleed=d*Math.Clamp((hint[2]-100)/120d,0,.105);
        double Start(double length,int percent)=>
            Math.Clamp(length*percent/100-d/2,-bleed,Math.Max(-bleed,length-d+bleed));
        return new(Start(w,hint[0]),Start(h,hint[1]),d,d);
    }
    double BadgeLeft=>Math.Clamp(PhotoBox().X-62,1,34);
    bool PhotoHit(double x,double y)
    {
        var b=PhotoBox();
        double r=b.Width/2;
        double dx=x-130,dy=y-b.Center.Y;
        if(dx*dx+dy*dy<=(r+5)*(r+5))return true;
        var side=Math.Abs(dx);
        var delta=new Point(side-r*.76,y-b.Y-12)*Matrix.CreateRotation(-.39);
        var ex=delta.X-Math.Clamp(delta.X,-1,1);
        var ey=delta.Y-Math.Clamp(delta.Y,-6,10);
        return ex*ex+ey*ey<=14*14 ||
            (y>=81 && y<=120 && Math.Abs(side-68)<25) ||
            (x>=BadgeLeft && x<=BadgeLeft+66 && y>=48 && y<=72) ||
            (x>=12 && x<=248 && y>=115 && y<=184);
    }
    // Extend the outermost edge for close-ups. No stretching of the actual photograph.
    static void PaintInside(DrawingContext c,Bitmap photo,Rect box)
    {
        var source=SourceBox(photo);
        var scale=box.Width/source.Width;
        var part=source.Intersect(new Rect(photo.Size));
        var dest=new Rect(box.X+(part.X-source.X)*scale,box.Y+(part.Y-source.Y)*scale,
            part.Width*scale,part.Height*scale);
        if(dest.Width<box.Width-.01 || dest.Height<box.Height-.01)
        {
            // Extend each side only where the round cutout goes beyond the image.
            if(dest.Width<box.Width-.01)
            {
                c.DrawImage(photo,new Rect(part.X,part.Y,1,part.Height),new Rect(box.X,dest.Y,dest.X-box.X+.5,dest.Height));
                c.DrawImage(photo,new Rect(part.Right-1,part.Y,1,part.Height),new Rect(dest.Right-.5,dest.Y,box.Right-dest.Right+.5,dest.Height));
            }
            if(dest.Height<box.Height-.01)
            {
                c.DrawImage(photo,new Rect(part.X,part.Y,part.Width,1),new Rect(dest.X,box.Y,dest.Width,dest.Y-box.Y+.5));
                c.DrawImage(photo,new Rect(part.X,part.Bottom-1,part.Width,1),new Rect(dest.X,dest.Bottom-.5,dest.Width,box.Bottom-dest.Bottom+.5));
            }
        }
        c.DrawImage(photo,part,dest);
    }
    void DrawPhoto(DrawingContext c,Bitmap photo)
    {
        var b=PhotoBox();
        var r=b.Width/2;
        c.DrawEllipse(B("4042392F"),null,b.Center+new Vector(0,3),r+4,r+4);
        for(int side=-1;side<=1;side+=2)
        {
            var tip=new Point(130+side*r*.76,b.Y+12);
            using var angle=c.PushTransform(Matrix.CreateRotation(.39*side,tip));
            c.DrawRectangle(B("FFF9EA"),null,new Rect(tip.X-15,tip.Y-20,30,44),14,14);
            c.DrawRectangle(B("D89668"),null,new Rect(tip.X-11,tip.Y-16,22,36),11,11);
            c.DrawRectangle(B("FFCAAD"),null,new Rect(tip.X-7,tip.Y-12,14,26),7,7);
        }
        c.DrawEllipse(B("FFF9EA"),null,b.Center,r+4,r+4);
        using var cut=c.PushGeometryClip(new EllipseGeometry(b));
        using var quality=c.PushRenderOptions(new RenderOptions {BitmapInterpolationMode=BitmapInterpolationMode.HighQuality});
        PaintInside(c,photo,b);
    }
}
