using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using System.Globalization;

namespace ZouzhiPaws;

internal enum Trick { Pat, Snack, HighFive }
internal enum Zone { Left, Right, Space, Enter }
internal readonly record struct Beat(Zone Zone, bool Down);
internal sealed class Motion
{
    private readonly long[] hits = [-1000, -1000, -1000, -1000];
    private int chain;
    internal Zone Hand { get; private set; }
    internal long Last, Heart = -9999, Spark = -9999;
    internal void Tap(Beat beat, long now)
    {
        if (!beat.Down) return;
        Hand = beat.Zone;
        chain = now - Last < 320 ? chain + 1 : 1;
        if (chain >= 10 && now - Spark > 2300) { Spark = now; chain = 0; }
        hits[(int)beat.Zone] = Last = now;
    }
    internal double Pulse(int i, long t)
    {
        var age = t - hits[i];
        return age < 0 || age > 190 ? 0 : Math.Sin(Math.PI * Math.Sqrt(age / 190.0));
    }
    internal int Delay(long t) => t - Last < 230 || t - Heart < 900 || t - Spark < 950 ? 16 :
        t - Last >= 300000 ? 220 : t - Last >= 30000 ? 125 : 1000;
}
internal sealed partial class Portrait : Control
{
    static readonly Dictionary<string, IBrush> Colors = new();
    static IBrush B(string hex) => Colors.TryGetValue(hex, out var b) ? b : Colors[hex] = Brush.Parse("#" + hex);
    static readonly Typeface Font = new("Microsoft YaHei UI, PingFang SC, sans-serif", FontStyle.Normal, FontWeight.Bold);
    readonly Dictionary<(string, double, string), FormattedText> labels = new();
    readonly DispatcherTimer timer = new();
    readonly System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
    internal readonly Motion State = new();
    internal Bitmap? Photo;
    internal int Skin;
    internal string PetName = "";
    internal bool PandaIllustration { get; set; }
    internal string Badge
    {
        get
        {
            var name = new StringInfo(PetName);
            return name.LengthInTextElements <= 5 ? PetName : name.SubstringByTextElements(0, 4) + "…";
        }
    }
    internal bool Running;
    internal long Override = -1;
    internal int Frames;
    internal bool Drink;
    // Only the current painted area exists. A new strike replaces it immediately.
    Rect lit;
    long litUntil;
    internal void Light(Rect cap)
    {
        lit = cap;
        litUntil = (Override >= 0 ? Override : watch.ElapsedMilliseconds) + 165;
        if (cap == default) InvalidateVisual();
    }
    internal Rect LightAt(long now)
    {
        if (now >= litUntil) lit = default;
        return lit;
    }
    bool animating;
    double nextFrame;
    int generation;
    public Portrait()
    {
        timer.Tick += (_, _) => Frame(default);
    }
    // Cache only the printed legends. The three keycap palettes share one layer.
    static readonly Rect PrintArea = new(18,119,224,59);
    static readonly Typeface KeyFont = new("Arial, Helvetica Neue, Segoe UI Symbol, sans-serif",
        FontStyle.Normal, FontWeight.Bold);
    static RenderTargetBitmap? print;
    static readonly Dictionary<string, FormattedText> keyLabels = new();
    static RenderTargetBitmap PrintedKeys()
    {
        if (print != null) return print;
        var layer = new RenderTargetBitmap(new PixelSize(896,236), new Vector(96,96));
        using (var context = layer.CreateDrawingContext())
        using (context.PushTransform(Matrix.CreateTranslation(-PrintArea.X,-PrintArea.Y) * Matrix.CreateScale(4,4)))
        {
            foreach (var cap in Keybed.Caps) PrintKey(context, cap, 0);
        }
        return print = layer;
    }

    static void PrintKey(DrawingContext context, Keybed.Cap cap, double travel)
    {
        var box = cap.Bounds;
        var text = cap.Legend;
        if (!keyLabels.TryGetValue(text, out var label))
        {
            label = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                KeyFont, 24, B("453C33"));
            keyLabels.Add(text,label);
        }
        // Fit wide function names independently of letter height.
        var height = text.Length == 1 ? 7.45 : text == "SPACE" ? 6.9 : 6.15;
        var sx = Math.Min(height / 24, (box.Width - 1.15) / Math.Max(1,label.Width));
        var sy = Math.Min(height / 24, sx * 1.45);
        var x = box.Center.X - label.Width * sx / 2;
        var y = box.Center.Y + travel - label.Height * sy / 2;
        using (context.PushTransform(Matrix.CreateScale(sx,sy) * Matrix.CreateTranslation(x,y)))
            context.DrawText(label, default);
    }

    internal void Start(bool enabled)
    {
        Running = enabled;
        if (enabled) { watch.Start(); Wake(); } else { timer.Stop(); watch.Stop(); animating = false; generation++; Light(default); }
    }
    void Wake()
    {
        if (!Running || animating) return;
        timer.Stop(); nextFrame = watch.Elapsed.TotalMilliseconds;
        Frame(default);
    }
    void Frame(TimeSpan _)
    {
        animating = false;
        if (!Running) return;
        if (lit != default && watch.ElapsedMilliseconds >= litUntil) Light(default);
        var delay = State.Delay(watch.ElapsedMilliseconds);
        var now = watch.Elapsed.TotalMilliseconds;
        if (delay != 16) { nextFrame = 0; if (delay != 1000) InvalidateVisual(); }
        else if (now >= nextFrame - 0.4)
        {
            InvalidateVisual();
            nextFrame = (now - nextFrame > 55 ? now : nextFrame) + 1000d / 60;
        }
        if (delay == 16 && TopLevel.GetTopLevel(this) is { } top)
        {
            animating = true;
            var current = generation;
            top.RequestAnimationFrame(t => { if (current == generation) Frame(t); });
        }
        else
        {
            timer.Interval = TimeSpan.FromMilliseconds(delay); timer.Start();
        }
    }
    internal void Tap(Beat beat) { if (Running) { State.Tap(beat, watch.ElapsedMilliseconds); if (beat.Down) Wake(); } }
    internal Trick Gesture { get; private set; }
    internal void Pat() => Play(Trick.Pat);
    internal void Play(Trick gesture)
    {
        Gesture = gesture;
        State.Last = State.Heart = Override >= 0 ? Override : watch.ElapsedMilliseconds;
        Wake();
    }
    internal double TopSpace { get;set; }
    internal bool HitAt(double x, double y)
    {
        y*=1+TopSpace/192;
        if(Bubble!=null && x>=78 && x<=258 && y>=1 && y<=28)return true;
        y-=TopSpace;
        if(Photo!=null)return PhotoHit(x,y);
        return Solid(x,y);
    }
    internal static bool Solid(double x, double y) =>
        (x >= 7 && x <= 74 && y >= 48 && y <= 72) ||
        (x >= 12 && x <= 248 && y >= 118 && y <= 184) ||
        Math.Pow((x - 130) / 69, 2) + Math.Pow((y - 83) / 64, 2) <= 1 ||
        (y > 24 && y < 75 && Math.Abs(x - 130) is > 26 and < 59);
    public override void Render(DrawingContext c)
    {
        Frames++;
        var t = Override >= 0 ? Override : watch.ElapsedMilliseconds;
        var age = t - State.Last;
        var sleep = age >= 300000;
        var pat = t - State.Heart < 900;
        var spark = t - State.Spark < 950;
        var u = Math.Clamp((t - State.Heart) / 900d, 0, 1);
        var lean = Math.Sin(u * Math.PI);
        var snack = pat && Gesture == Trick.Snack;
        var highFive = pat && Gesture == Trick.HighFive;
        var rub = lean * Math.Sin(u * Math.PI * 2) * (snack ? .14 : highFive ? .45 : 1);
        var hop = lean * Math.Sin(u * Math.PI * 4);
        double l = State.Pulse(0, t), r = State.Pulse(1, t), sp = State.Pulse(2, t), en = State.Pulse(3, t);
        var push = Math.Max(Math.Max(l, r), Math.Max(sp, en * .7));
        var nod = sleep ? 26 + Math.Sin(t * .002) : 4 * push + (age > 30000 ? 1.6 * Math.Sin(t * .002) : 0);
        using var scale = c.PushTransform(Matrix.CreateScale(Bounds.Width / 260, Bounds.Height / (192+TopSpace)));
        using var offset=c.PushTransform(Matrix.CreateTranslation(0,TopSpace));
        void O(string col, double x, double y, double a, double b) => c.DrawEllipse(B(col), null, new(x, y), a, b);
        void R(string col, double x, double y, double w, double h, double radius) => c.DrawRectangle(B(col), null, new Rect(x, y, w, h), radius, radius);
        void Label(string text, double x, double y, double size, string color)
        {
            if (!labels.TryGetValue((text, size, color), out var f))
                labels[(text, size, color)] = f = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Font, size, B(color));
            c.DrawText(f, new Point(x - f.Width / 2, y));
        }
        const string cream = "FFF9EA", ink = "554235", pink = "F6A899";
        bool panda = Photo == null && PandaIllustration;
        O("23503D31", 130, 177, 116, 10);
        nod += snack ? lean * (6 + 4 * Math.Sin(u * 24)) : highFive ? -10 * lean : 3 * hop - 5 * lean;
        bool classicHead=Photo==null;
        if(classicHead) O("3F42392F", 130 + rub * 8, 92 + nod, 68, 60);
        using (c.PushTransform(Matrix.CreateTranslation(-130, -84) * Matrix.CreateRotation(rub * .17) * Matrix.CreateScale(1 + push * .027 + hop * .023, 1 - push * .044 - hop * .03) * Matrix.CreateTranslation(130 + rub * 8, 84 + nod)))
        {
            if(classicHead) for (int side = -1; side <= 1; side += 2)
            {
                using var flip = c.PushTransform(Matrix.CreateScale(side, 1) * Matrix.CreateTranslation(130, 0));
                using var tilt = c.PushTransform(Matrix.CreateRotation(.32 + lean * .19 * Math.Sin(u * 22 + side), new Point(44, 49)));
                if (panda) { O(cream, 43, 39, 22, 22); O("464548", 43, 39, 18, 18); continue; }
                R(cream, 24, 18, 35, 55, 15); R("D89668", 28, 22, 27, 46, 13); R("FFCAAD", 34, 27, 14, 32, 7);
            }
            if(classicHead) O(cream, 130, 81, 65, 59);
            if (Photo is { } photo)
            {
                DrawPhoto(c,photo);
                if (sleep) { R("EFFFF6DF", 90, 66, 80, 27, 13); Label("⌒   ⌒", 130, 68, 16, ink); }
            }
            else
            {
                O(panda ? "F3ECE2" : "F0BC85", 130, 81, 60, 54); O(panda ? "FFFCF3" : "FFDFB5", 130, 94, 55, 40);
                if (!panda) for (int i = -1; i < 2; i++) R("CB8653", 127 + i * 14, 29 + Math.Abs(i) * 3, 6, 17 - Math.Abs(i) * 4, 3);
                for (int side = -1; side <= 1; side += 2)
                {
                    var x = 130 + side * 26; O(pink, x + side * 10, 92, 9, 4);
                    if (sleep || pat || age > 30000 && t % 3900 < 180) Label("⌒", x, 70, 17, ink);
                    else if (panda) { O("464548", x, 78, 14, 13); O("26242A", x, 78, 7, 8); O(cream, x - 2, 75, 3, 3); }
                    else { O(ink, x, 78, 6, 8); O(cream, x - 2, 75, 2, 2); }
                    O(cream, 130 + side * 9, 95, 13, 10);
                }
                O(ink, 130, 89, 5, 3.6);
            }
        }
        var (baseColor, key) = Travel.Palette[Skin];
        R("846E5C", 12, 121, 236, 61, 17); R(baseColor, 12, 116, 236, 61, 17); R(cream, 15, 115, 230, 58, 15);
        var active = LightAt(t);
        foreach (var cap in Keybed.Caps)
        {
            var box = cap.Bounds;
            var color = cap.Tint == 2 ? "F2B7A4" : cap.Tint == 1 ? key : "F2E4CF";
            R(baseColor, box.X, box.Y + 1.25, box.Width, box.Height, 2.2);
            R(color, box.X, box.Y, box.Width, box.Height, 2.2);
        }
        using (c.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))
            c.DrawImage(PrintedKeys(), PrintArea);
        double reachBase=TopSpace>0 && Photo!=null ? 68 : 54;
        for (int side = -1; side <= 1; side += 2)
        {
            var x = 130 + side * (reachBase - sp * (reachBase-25) + (side > 0 ? en * 35 : 0));
            var y = 101 + Math.Max(sp * 44, side < 0 ? l * 18 : Math.Max(r * 18, en * 13)) + (sleep ? 25 : 0);
            if (active != default)
            {
                // Reach just above the illuminated cap, keeping its face visible.
                var reach = State.Pulse((int)State.Hand, t);
                var both = State.Hand == Zone.Space;
                var hand = State.Hand == Zone.Left || (State.Hand == Zone.Enter && active.Center.X < 92) ? -1 : 1;
                if (both || side == hand)
                {
                    var target = active.Center.X + (both ? side * 24 : 0);
                    x = 130 + side * reachBase;
                    x += (Math.Clamp(target, 26, 234) - x) * reach;
                    y = 104 + (active.Y - 121) * reach;
                }
            }
            x -= side * lean * 10;
            y -= lean * 7 + side * rub * 6;
            if (highFive && side > 0)
            {
                var lift = Math.Min(1, lean * 1.5);
                var baseX = x; var baseY = y;
                x += lift * (18 + 6 * Math.Sin(18*u)); y -= lift * 43;
                var wrist = Matrix.CreateRotation(Math.Atan2(x-baseX,baseY-y)) *
                    Matrix.CreateTranslation(baseX,baseY);
                using (c.PushTransform(wrist))
                {
                    R("DEA879",-14,-45*lift-12,28,45*lift+24,14);
                    R(cream,-12,-45*lift-10,24,45*lift+20,12);
                }
                O("DCA476", x, y, 22, 21); O(cream,x,y,20,19);
                O(pink,x,y+5,10,7);
                for(int i=-1;i<=1;i++) O(pink,x+i*10,y-10+Math.Abs(i)*4,3.8,4.5);
                using var glow = c.PushOpacity(lean);
                Label("✦",x+26,y-27,19,"E39B34"); Label("✦",x-17,y-38,14,"F49E83");
                continue;
            }
            if (snack) { x -= side * 17 * lean; y += lean * 6; }
            O("38574531", x, y + 5, 24, 18); O("DCA476", x, y, 24, 19); O(cream, x, y - 1, 22, 17);
            for (int i = -1; i <= 1; i++) { O("E8C8AA", x + 12 * i, y + 7, 9, 10); O(cream, x + 12 * i, y + 5, 9, 10); }
        }
        if (snack)
        {
            double arrive = Math.Pow(1 - Math.Min(1, u / .5), 2);
            double bite = Math.Clamp((.8 - u) * 4,0,1);
            if (bite > 0)
            {
                using var fish = c.PushTransform(Matrix.CreateScale(bite,bite) *
                    Matrix.CreateRotation(-.23 + .25 * Math.Sin(u * 15)) *
                    Matrix.CreateTranslation(130 + 93 * arrive, 107 - 45 * arrive - 8 * Math.Sin(u*6)));
                O("B87439",17,-4,6,5); O("B87439",17,4,6,5);
                O("A9612A",0,0,16,9); O("F5BC68",0,-1,14.6,7.5);
                O(ink,-8,-2,2,2); R("CF7332",1,-6,2,10,1); R("CF7332",6,-5,2,8,1);
            }
            if (u > .57)
            {
                using var crumbs = c.PushOpacity(Math.Sin((u-.57)/.43*Math.PI));
                for (int i=-1;i<=1;i++) O("E79E44",130+i*(12+50*(u-.57)),100+80*Math.Pow(u-.64,2)+4*i,2.3,2.3);
            }
        }
        // Last pass keeps even the top row visible behind the paws.
        if (active != default)
        {
            var x = active.X; var y = active.Y + .8;
            var w = active.Width; var h = active.Height;
            R("65FF9A27", x - 2, y - 2, w + 4, h + 4, 3.5);
            R("D55A28", x - .7, y - .7, w + 1.4, h + 1.4, 2.5);
            R("FF9B32", x, y, w, h, 2);
            R("FFE691", x + 1, y + .7, w - 2, h * .44, 1.4);
            foreach (var cap in Keybed.Caps)
                if (cap.Bounds == active) { PrintKey(c, cap, .8); break; }
        }
        if (sleep) Label("z Z z", 207, 39 + Math.Sin(t * .003) * 4, 17, cream);
        if (PetName.Length > 0)
        {
            var name = Badge;
            var size = name.Length <= 3 ? 14 : 11;
            using var badgePosition=c.PushTransform(Matrix.CreateTranslation(Photo!=null?BadgeLeft-7:0,0));
            R("42553D2D", 7, 50, 66, 24, 12);
            R(cream, 7, 48, 66, 24, 12);
            R("456C57", 9, 50, 62, 20, 10);
            Label(name, 40, 60 - size * .65, size, cream);
        }
        DrawTravel(c, t, Label);
        if (Bubble != null) return;
        if (Drink) { R(cream, 156, 20, 96, 26, 12); Label("喝口水吧", 204, 24, 14, ink); }
        else if (pat && Gesture == Trick.Pat)
        {
            for (int k = 0; k < 3; k++) {
                var a = Math.Clamp((u - k * .105) / .79, 0, 1);
                using var fade = c.PushOpacity(Math.Sin(a * Math.PI));
                Label("♥", 191 + k * 18 + 5 * Math.Sin(a * 5 + k), 60 - 55 * a, 17 + k, "ED786A");
            }
        }
        else if (spark)
        {
            var y = 26 - 17 * (t - State.Spark) / 960.0;
            R(cream, 161, y, 88, 25, 12);
            Label("认真上班 +1", 205, y + 4, 12, ink);
        }
    }
}
