// 用 Mac 自带的 CoreGraphics 顶替 Windows 的 GDI+，像素格式和 Windows 一样（32 位、预乘透明度、BGRA）。
// 同一份绘图代码（包括直接改像素的烟花光效）在 Mac 上就能原样用：Mac 版 App 和 test/sim 的测试都靠它。
// 真 GDI+ 会报错的画法，这里也故意报错，好在 Mac 上就把 Windows 版的毛病测出来。
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace System.Drawing.Imaging { public enum PixelFormat { Format32bppPArgb } }
namespace System.Drawing.Text { public enum TextRenderingHint { SystemDefault, AntiAlias, AntiAliasGridFit } }
namespace System.Drawing.Drawing2D
{
    public enum SmoothingMode { None, AntiAlias }
    public enum CompositingMode { SourceOver, SourceCopy }
    public enum LineCap { Flat, Round }
    public enum LineJoin { Miter, Bevel, Round }
    public enum FillMode { Alternate, Winding }
    public enum FlushIntention { Flush, Sync }
    public class GraphicsState { internal float[] M; }
    public class LinearGradientBrush : Brush
    {
        internal RectangleF R; internal Color C1, C2; internal float Ang;
        public LinearGradientBrush(RectangleF r, Color c1, Color c2, float angle) { if (!(r.Width > 0 && r.Height > 0)) throw new ArgumentException("真 GDI+ 会报错：渐变区域宽高不是正数"); R = r; C1 = c1; C2 = c2; Ang = angle; }
    }
    public class GraphicsPath : IDisposable
    {
        internal readonly List<float> P = new List<float>(); internal readonly List<char> Op = new List<char>();
        bool open;
        public FillMode FillMode;
        public GraphicsPath() { }
        public GraphicsPath(FillMode m) { FillMode = m; }
        public void Dispose() { }
        public void Reset() { P.Clear(); Op.Clear(); open = false; }
        public int PointCount { get { return P.Count / 2; } }
        void M(float x, float y) { if (open) L(x, y); else { Op.Add('M'); P.Add(x); P.Add(y); open = true; } }
        void L(float x, float y) { Op.Add('L'); P.Add(x); P.Add(y); }
        void C(float a, float b, float c, float d, float e, float f) { Op.Add('C'); P.Add(a); P.Add(b); P.Add(c); P.Add(d); P.Add(e); P.Add(f); }
        public void StartFigure() { open = false; }
        public void CloseFigure() { Op.Add('Z'); open = false; }
        public void AddPolygon(PointF[] pts) { if (pts.Length < 3) throw new ArgumentException("真 GDI+ 会报错：多边形少于 3 点"); open = false; for (int i = 0; i < pts.Length; i++) if (i == 0) M(pts[0].X, pts[0].Y); else L(pts[i].X, pts[i].Y); CloseFigure(); }
        public void AddLine(float x1, float y1, float x2, float y2) { M(x1, y1); L(x2, y2); }
        public void AddBezier(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4) { M(x1, y1); C(x2, y2, x3, y3, x4, y4); }
        public void AddEllipse(float x, float y, float w, float h) { open = false; AddArc(x, y, w, h, 0, 360); CloseFigure(); }
        public void AddRectangle(RectangleF r) { AddPolygon(new[] { new PointF(r.Left, r.Top), new PointF(r.Right, r.Top), new PointF(r.Right, r.Bottom), new PointF(r.Left, r.Bottom) }); }
        public void AddArc(float x, float y, float w, float h, float start, float sweep)
        { if (!(w > 0 && h > 0)) throw new ArgumentException("真 GDI+ 会报错：圆弧宽高不是正数");
            float cx = x + w / 2, cy = y + h / 2, rx = w / 2, ry = h / 2;
            int n = Math.Max(1, (int)Math.Ceiling(Math.Abs(sweep) / 45.0));
            double a = start * Math.PI / 180, d = sweep * Math.PI / 180 / n, k = 4.0 / 3 * Math.Tan(d / 4);
            M((float)(cx + rx * Math.Cos(a)), (float)(cy + ry * Math.Sin(a)));
            for (int i = 0; i < n; i++, a += d)
            {
                double b = a + d;
                C((float)(cx + rx * (Math.Cos(a) - k * Math.Sin(a))), (float)(cy + ry * (Math.Sin(a) + k * Math.Cos(a))),
                  (float)(cx + rx * (Math.Cos(b) + k * Math.Sin(b))), (float)(cy + ry * (Math.Sin(b) - k * Math.Cos(b))),
                  (float)(cx + rx * Math.Cos(b)), (float)(cy + ry * Math.Sin(b)));
            }
        }
        public void AddClosedCurve(PointF[] p, float tension)
        { if (p.Length < 3) throw new ArgumentException("真 GDI+ 会报错：闭合曲线少于 3 点");
            open = false; int n = p.Length; float t = tension / 3f;
            M(p[0].X, p[0].Y);
            for (int i = 0; i < n; i++)
            {
                PointF p0 = p[(i + n - 1) % n], p1 = p[i], p2 = p[(i + 1) % n], p3 = p[(i + 2) % n];
                C(p1.X + (p2.X - p0.X) * t, p1.Y + (p2.Y - p0.Y) * t, p2.X - (p3.X - p1.X) * t, p2.Y - (p3.Y - p1.Y) * t, p2.X, p2.Y);
            }
            CloseFigure();
        }
        public void AddCurve(PointF[] p, float tension)
        { if (p.Length < 2) throw new ArgumentException("真 GDI+ 会报错：曲线少于 2 点");
            int n = p.Length; float t = tension / 3f;
            M(p[0].X, p[0].Y);
            for (int i = 0; i + 1 < n; i++)
            {
                PointF p0 = p[Math.Max(0, i - 1)], p1 = p[i], p2 = p[i + 1], p3 = p[Math.Min(n - 1, i + 2)];
                C(p1.X + (p2.X - p0.X) * t, p1.Y + (p2.Y - p0.Y) * t, p2.X - (p3.X - p1.X) * t, p2.Y - (p3.Y - p1.Y) * t, p2.X, p2.Y);
            }
        }
    }
}

namespace System.Drawing
{
    public enum GraphicsUnit { Pixel, Point }
    [Flags] public enum FontStyle { Regular = 0, Bold = 1, Italic = 2 }
    public enum StringAlignment { Near, Center, Far }
    [Flags] public enum StringFormatFlags { NoWrap = 0x1000, MeasureTrailingSpaces = 0x800 }
    public class StringFormat : IDisposable
    {
        public StringAlignment Alignment, LineAlignment; public StringFormatFlags FormatFlags;
        public StringFormat() { }
        public StringFormat(StringFormat f) { }
        public static StringFormat GenericTypographic { get { return new StringFormat(); } }
        public void Dispose() { }
    }
    public class FontFamily : IDisposable
    {
        public string Name;
        public FontFamily(string n) { Name = n; if (n == "STXingkai" || n == "LiSu") throw new ArgumentException("没有这个字体"); }
        public void Dispose() { }
    }
    public class Font : IDisposable
    {
        public string Name; public float Size; public FontStyle Style;
        internal IntPtr CT;
        public Font(string name, float size, FontStyle st, GraphicsUnit u) { if (!(size > 0)) throw new ArgumentException("真 GDI+ 会报错：字号不是正数"); Name = name; Size = size; Style = st; CT = CGText.MakeFont(name, size, (st & FontStyle.Bold) != 0); }
        public Font(FontFamily f, float size, FontStyle st, GraphicsUnit u) : this(f.Name, size, st, u) { }
        public void Dispose() { }
    }
    public abstract class Brush : IDisposable { public void Dispose() { } }
    public class SolidBrush : Brush { public Color Color; public SolidBrush(Color c) { Color = c; } }
    public class Pen : IDisposable
    {
        public Color Color; public float Width; public LineCap StartCap, EndCap; public LineJoin LineJoin;
        public Pen(Color c, float w) { Color = c; Width = w; }
        public void Dispose() { }
    }
    public abstract class Image : IDisposable { public abstract void Dispose(); }
    public class Bitmap : Image
    {
        public int Width, Height; public IntPtr Bits; bool own;
        public Bitmap(int w, int h, PixelFormat f) { Width = w; Height = h; Bits = Marshal.AllocHGlobal(w * h * 4); own = true; var z = new byte[w * h * 4]; Marshal.Copy(z, 0, Bits, z.Length); }
        public Bitmap(int w, int h, int stride, PixelFormat f, IntPtr bits) { Width = w; Height = h; Bits = bits; if (stride != w * 4) throw new ArgumentException("stride"); }
        public override void Dispose() { if (own && Bits != IntPtr.Zero) { Marshal.FreeHGlobal(Bits); Bits = IntPtr.Zero; } }
        // bg 不透明时先垫一层底色
        public void SavePng(string file, int bg)
        {
            var px = new int[Width * Height]; Marshal.Copy(Bits, px, 0, px.Length);
            Png.Write(file, Width, Height, px, bg);
        }
    }
    public static class Png
    {
        static uint[] crcT;
        static uint Crc(byte[] d, int n, uint c)
        {
            if (crcT == null) { crcT = new uint[256]; for (uint i = 0; i < 256; i++) { uint k = i; for (int j = 0; j < 8; j++) k = (k & 1) != 0 ? 0xEDB88320u ^ (k >> 1) : k >> 1; crcT[i] = k; } }
            for (int i = 0; i < n; i++) c = crcT[(c ^ d[i]) & 255] ^ (c >> 8);
            return c;
        }
        static void Chunk(Stream s, string t, byte[] d)
        {
            byte[] l = { (byte)(d.Length >> 24), (byte)(d.Length >> 16), (byte)(d.Length >> 8), (byte)d.Length }; s.Write(l, 0, 4);
            var tb = System.Text.Encoding.ASCII.GetBytes(t); s.Write(tb, 0, 4); s.Write(d, 0, d.Length);
            uint c = ~Crc(d, d.Length, Crc(tb, 4, 0xFFFFFFFF));
            byte[] cb = { (byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)c }; s.Write(cb, 0, 4);
        }
        public static void Write(string file, int w, int h, int[] px, int bg)
        {
            bool alpha = ((uint)bg >> 24) == 0; int bpp = alpha ? 4 : 3;
            var raw = new byte[(w * bpp + 1) * h]; int o = 0;
            int br = (bg >> 16) & 255, bgg = (bg >> 8) & 255, bb = bg & 255;
            for (int y = 0; y < h; y++)
            {
                raw[o++] = 0;
                for (int x = 0; x < w; x++)
                {
                    int p = px[y * w + x]; int a = (int)((uint)p >> 24), r = (p >> 16) & 255, g = (p >> 8) & 255, b = p & 255;
                    if (alpha) { if (a > 0 && a < 255) { r = Math.Min(255, r * 255 / a); g = Math.Min(255, g * 255 / a); b = Math.Min(255, b * 255 / a); } raw[o++] = (byte)r; raw[o++] = (byte)g; raw[o++] = (byte)b; raw[o++] = (byte)a; }
                    else { raw[o++] = (byte)Math.Min(255, r + br * (255 - a) / 255); raw[o++] = (byte)Math.Min(255, g + bgg * (255 - a) / 255); raw[o++] = (byte)Math.Min(255, b + bb * (255 - a) / 255); }
                }
            }
            using (var fs = File.Create(file))
            {
                fs.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, 0, 8);
                Chunk(fs, "IHDR", new byte[] { (byte)(w >> 24), (byte)(w >> 16), (byte)(w >> 8), (byte)w, (byte)(h >> 24), (byte)(h >> 16), (byte)(h >> 8), (byte)h, 8, (byte)(alpha ? 6 : 2), 0, 0, 0 });
                var ms = new MemoryStream(); using (var z = new ZLibStream(ms, CompressionLevel.Fastest, true)) z.Write(raw, 0, raw.Length);
                Chunk(fs, "IDAT", ms.ToArray()); Chunk(fs, "IEND", new byte[0]);
            }
        }
    }

    static class CGText
    {
        const string CF = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation", CT = "/System/Library/Frameworks/CoreText.framework/CoreText";
        [DllImport(CF)] static extern IntPtr CFStringCreateWithCharacters(IntPtr a, [MarshalAs(UnmanagedType.LPWStr)] string s, long n);
        [DllImport(CF)] static extern void CFRelease(IntPtr p);
        [DllImport(CF)] static extern IntPtr CFDictionaryCreate(IntPtr a, IntPtr[] k, IntPtr[] v, long n, IntPtr kc, IntPtr vc);
        [DllImport(CF)] static extern IntPtr CFAttributedStringCreate(IntPtr a, IntPtr s, IntPtr d);
        [DllImport(CT)] static extern IntPtr CTFontCreateUIFontForLanguage(uint kind, double size, IntPtr lang);
        [DllImport(CT)] static extern IntPtr CTFontCreateWithName(IntPtr n, double size, IntPtr m);
        [DllImport(CT)] static extern IntPtr CTFontCreateCopyWithSymbolicTraits(IntPtr f, double size, IntPtr m, uint v, uint mask);
        [DllImport(CT)] static extern IntPtr CTLineCreateWithAttributedString(IntPtr s);
        [DllImport(CT)] static extern double CTLineGetTypographicBounds(IntPtr l, out double asc, out double desc, out double lead);
        [DllImport(CT)] static extern void CTLineDraw(IntPtr l, IntPtr ctx);
        static IntPtr hCT, hCF;
        static IntPtr Sym(bool ct, string n) { if (hCT == IntPtr.Zero) { hCT = NativeLibrary.Load(CT); hCF = NativeLibrary.Load(CF); } return NativeLibrary.GetExport(ct ? hCT : hCF, n); }
        static readonly Dictionary<string, IntPtr> cache = new Dictionary<string, IntPtr>();
        public static IntPtr MakeFont(string name, float size, bool bold)
        {
            string key = name + size + bold; IntPtr f; if (cache.TryGetValue(key, out f)) return f;
            if (name == "Segoe UI") { f = CTFontCreateUIFontForLanguage(bold ? 3u : 2u, size, IntPtr.Zero); if (f != IntPtr.Zero) { if (cache.Count > 400) cache.Clear(); cache[key] = f; return f; } }      // 英文界面用系统自己的字体
            string n = name == "Georgia" ? (bold ? "Georgia-Bold" : "Georgia") : name == "KaiTi" ? (bold ? "STKaitiSC-Bold" : "STKaitiSC-Regular") : (bold ? "PingFangSC-Semibold" : "PingFangSC-Regular");
            IntPtr s = CFStringCreateWithCharacters(IntPtr.Zero, n, n.Length);
            f = CTFontCreateWithName(s, size, IntPtr.Zero); CFRelease(s);
            // 楷体是系统按需下载的字体，有的 Mac 上没有（系统会悄悄换成西文字体）：没有就用系统必带的粗宋体
            if (name == "KaiTi") { if (!hasKai.HasValue) hasKai = PsName(f).StartsWith("STKaiti"); if (!hasKai.Value) { n = bold ? "STSongti-SC-Black" : "STSongti-SC-Bold"; s = CFStringCreateWithCharacters(IntPtr.Zero, n, n.Length); CFRelease(f); f = CTFontCreateWithName(s, size, IntPtr.Zero); CFRelease(s); } }
            if (cache.Count > 400) cache.Clear(); cache[key] = f; return f;
        }
        public static bool? hasKai;
        [DllImport(CT)] static extern IntPtr CTFontCopyPostScriptName(IntPtr f);
        [DllImport(CF)] static extern bool CFStringGetCString(IntPtr s, byte[] b, long n, uint enc);
        static string PsName(IntPtr f) { IntPtr s = CTFontCopyPostScriptName(f); var b = new byte[128]; CFStringGetCString(s, b, b.Length, 0x08000100); CFRelease(s); int n = Array.IndexOf(b, (byte)0); return System.Text.Encoding.UTF8.GetString(b, 0, n < 0 ? 0 : n); }
        public static Func<string, string, string> Fake;      // 测试用：假装是 Windows，画字之前先把字换掉（没有的字换成方框）
        static IntPtr Line(string s, Font f)
        {
            if (Fake != null) s = Fake(s, f.Name);
            IntPtr cs = CFStringCreateWithCharacters(IntPtr.Zero, s, s.Length);
            IntPtr kFont = Marshal.ReadIntPtr(Sym(true, "kCTFontAttributeName")), kCtx = Marshal.ReadIntPtr(Sym(true, "kCTForegroundColorFromContextAttributeName")), yes = Marshal.ReadIntPtr(Sym(false, "kCFBooleanTrue"));
            IntPtr d = CFDictionaryCreate(IntPtr.Zero, new[] { kFont, kCtx }, new[] { f.CT, yes }, 2, Sym(false, "kCFTypeDictionaryKeyCallBacks"), Sym(false, "kCFTypeDictionaryValueCallBacks"));
            IntPtr a = CFAttributedStringCreate(IntPtr.Zero, cs, d); IntPtr l = CTLineCreateWithAttributedString(a);
            CFRelease(cs); CFRelease(d); CFRelease(a); return l;
        }
        public static SizeF Measure(string s, Font f) { double a, d, l; IntPtr ln = Line(s, f); double w = CTLineGetTypographicBounds(ln, out a, out d, out l); CFRelease(ln); return new SizeF((float)w, (float)(f.Size * 1.32)); }
        // 字的轮廓。系统会给每个角度、每个大小的字各存一张小图：晃来晃去、边飘边变大的字一分钟能攒出几千张，内存跟着涨。
        // 所以桌面上的字（Graphics.Outline）和转着的字都按轮廓画：一句话只存一份 Base 号的轮廓，要多大就缩放多大。
        // 彩色表情没有轮廓，Path 是 0，还走老办法
        const float Base = 64;
        [DllImport(CT)] static extern IntPtr CTLineGetGlyphRuns(IntPtr l);
        [DllImport(CT)] static extern long CTRunGetGlyphCount(IntPtr r);
        [DllImport(CT)] static extern IntPtr CTRunGetAttributes(IntPtr r);
        [DllImport(CT)] static extern void CTRunGetGlyphs(IntPtr r, CFRange q, [Out] ushort[] g);
        [DllImport(CT)] static extern void CTRunGetPositions(IntPtr r, CFRange q, [Out] CG.Pt[] p);
        [DllImport(CT)] static extern uint CTFontGetSymbolicTraits(IntPtr f);
        [DllImport(CT)] static extern IntPtr CTFontCreatePathForGlyph(IntPtr f, ushort g, IntPtr m);
        [DllImport(CF)] static extern long CFArrayGetCount(IntPtr a);
        [DllImport(CF)] static extern IntPtr CFArrayGetValueAtIndex(IntPtr a, long i);
        [DllImport(CF)] static extern IntPtr CFDictionaryGetValue(IntPtr d, IntPtr k);
        [StructLayout(LayoutKind.Sequential)] struct CFRange { public long At, N; }
        class Shape { public IntPtr Path; public float Asc, Desc, W, B; }
        static readonly Dictionary<string, Shape> shapes = new Dictionary<string, Shape>();
        public static int ShapeCount { get { return shapes.Count; } }
        static Shape ShapeOf(string s, Font f)
        {
            string key = f.Name + ((f.Style & FontStyle.Bold) != 0 ? "|b|" : "|r|") + s; Shape o; if (shapes.TryGetValue(key, out o)) return o;
            if (shapes.Count > 200) { foreach (var v in shapes.Values) if (v.Path != IntPtr.Zero) CG.CGPathRelease(v.Path); shapes.Clear(); }
            float bs = f.Name == "Segoe UI" ? 16 : Base;      // 系统的英文字体大字挤、小字松，按平时用的大小存轮廓
            double a, d, l; IntPtr ln = Line(s, new Font(f.Name, bs, f.Style, GraphicsUnit.Pixel)); double w = CTLineGetTypographicBounds(ln, out a, out d, out l); o = new Shape { Asc = (float)a, Desc = (float)d, W = (float)w, B = bs };
            IntPtr path = CG.CGPathCreateMutable(), runs = CTLineGetGlyphRuns(ln), kFont = Marshal.ReadIntPtr(Sym(true, "kCTFontAttributeName")); bool color = false;
            for (long i = 0; i < CFArrayGetCount(runs) && !color; i++)
            {
                IntPtr r = CFArrayGetValueAtIndex(runs, i), rf = CFDictionaryGetValue(CTRunGetAttributes(r), kFont); if (rf == IntPtr.Zero || (CTFontGetSymbolicTraits(rf) & (1u << 13)) != 0) { color = true; break; }
                long n = CTRunGetGlyphCount(r); var gl = new ushort[n]; var ps = new CG.Pt[n]; CTRunGetGlyphs(r, new CFRange(), gl); CTRunGetPositions(r, new CFRange(), ps);
                for (long j = 0; j < n; j++) { IntPtr gp = CTFontCreatePathForGlyph(rf, gl[j], IntPtr.Zero); if (gp == IntPtr.Zero) continue; var m = new CG.Mat(1, 0, 0, 1, ps[j].X, ps[j].Y); CG.CGPathAddPath(path, ref m, gp); CG.CGPathRelease(gp); }
            }
            CFRelease(ln); if (color) CG.CGPathRelease(path); else o.Path = path; shapes[key] = o; return o;
        }

        public static SizeF Measure(string s, Font f, bool live) { if (live) { var o = ShapeOf(s, f); if (o.Path != IntPtr.Zero) return new SizeF(o.W * f.Size / o.B, f.Size * 1.32f); } return Measure(s, f); }
        // 在当前坐标系（y 向下）里，左上角 (x, y) 画一行。live = 按轮廓画
        public static void Draw(IntPtr ctx, string s, Font f, float x, float y, bool live)
        {
            float lh = f.Size * 1.32f;
            if (live)
            {
                var o = ShapeOf(s, f);
                if (o.Path != IntPtr.Zero)
                {
                    float q = f.Size / o.B; CG.CGContextTranslateCTM(ctx, x, y + (lh - (o.Asc + o.Desc) * q) / 2 + o.Asc * q); CG.CGContextScaleCTM(ctx, q, -q); CG.CGContextBeginPath(ctx); CG.CGContextAddPath(ctx, o.Path);
                    // 系统画字会加粗一点点，轮廓描一圈细边，跟它一样粗：不然车一停，字就忽然变粗
                    CG.CGContextSetLineWidth(ctx, .25 / q); CG.CGContextSetLineJoin(ctx, 1); CG.CGContextDrawPath(ctx, 3); return;
                }
            }
            double a, d, l; IntPtr ln = Line(s, f); CTLineGetTypographicBounds(ln, out a, out d, out l);
            float basel = y + (lh - (float)(a + d)) / 2 + (float)a;
            CG.CGContextTranslateCTM(ctx, x, basel); CG.CGContextScaleCTM(ctx, 1, -1);
            CG.CGContextSetTextMatrix(ctx, new CG.Mat(1, 0, 0, 1, 0, 0)); CG.CGContextSetTextPosition(ctx, 0, 0);
            CTLineDraw(ln, ctx); CFRelease(ln);
        }
    }

    static class CG
    {
        const string L = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
        [StructLayout(LayoutKind.Sequential)] public struct Mat { public double A, B, C, D, X, Y; public Mat(double a, double b, double c, double d, double x, double y) { A = a; B = b; C = c; D = d; X = x; Y = y; } }
        [StructLayout(LayoutKind.Sequential)] public struct Rect { public double X, Y, W, H; public Rect(double x, double y, double w, double h) { X = x; Y = y; W = w; H = h; } }
        [StructLayout(LayoutKind.Sequential)] public struct Pt { public double X, Y; public Pt(double x, double y) { X = x; Y = y; } }
        [DllImport(L)] public static extern IntPtr CGColorSpaceCreateDeviceRGB();
        [DllImport(L)] public static extern IntPtr CGBitmapContextCreate(IntPtr data, long w, long h, long bpc, long bpr, IntPtr cs, uint info);
        [DllImport(L)] public static extern void CGContextRelease(IntPtr c);
        [DllImport(L)] public static extern void CGContextSaveGState(IntPtr c);
        [DllImport(L)] public static extern void CGContextRestoreGState(IntPtr c);
        [DllImport(L)] public static extern void CGContextConcatCTM(IntPtr c, Mat m);
        [DllImport(L)] public static extern void CGContextTranslateCTM(IntPtr c, double x, double y);
        [DllImport(L)] public static extern void CGContextScaleCTM(IntPtr c, double x, double y);
        [DllImport(L)] public static extern void CGContextSetRGBFillColor(IntPtr c, double r, double g, double b, double a);
        [DllImport(L)] public static extern void CGContextSetRGBStrokeColor(IntPtr c, double r, double g, double b, double a);
        [DllImport(L)] public static extern void CGContextSetLineWidth(IntPtr c, double w);
        [DllImport(L)] public static extern void CGContextSetLineCap(IntPtr c, int cap);
        [DllImport(L)] public static extern void CGContextSetLineJoin(IntPtr c, int j);
        [DllImport(L)] public static extern void CGContextSetShouldAntialias(IntPtr c, bool on);
        [DllImport(L)] public static extern void CGContextSetBlendMode(IntPtr c, int m);
        [DllImport(L)] public static extern void CGContextBeginPath(IntPtr c);
        [DllImport(L)] public static extern void CGContextMoveToPoint(IntPtr c, double x, double y);
        [DllImport(L)] public static extern void CGContextAddLineToPoint(IntPtr c, double x, double y);
        [DllImport(L)] public static extern void CGContextAddCurveToPoint(IntPtr c, double a, double b, double d, double e, double x, double y);
        [DllImport(L)] public static extern void CGContextClosePath(IntPtr c);
        [DllImport(L)] public static extern void CGContextAddEllipseInRect(IntPtr c, Rect r);
        [DllImport(L)] public static extern void CGContextAddRect(IntPtr c, Rect r);
        [DllImport(L)] public static extern void CGContextFillPath(IntPtr c);
        [DllImport(L)] public static extern void CGContextAddPath(IntPtr c, IntPtr p);
        [DllImport(L)] public static extern void CGContextDrawPath(IntPtr c, int mode);
        [DllImport(L)] public static extern IntPtr CGPathCreateMutable();
        [DllImport(L)] public static extern void CGPathAddPath(IntPtr p, ref Mat m, IntPtr q);
        [DllImport(L)] public static extern void CGPathRelease(IntPtr p);
        [DllImport(L)] public static extern void CGContextEOFillPath(IntPtr c);
        [DllImport(L)] public static extern void CGContextStrokePath(IntPtr c);
        [DllImport(L)] public static extern void CGContextClip(IntPtr c);
        [DllImport(L)] public static extern void CGContextEOClip(IntPtr c);
        [DllImport(L)] public static extern IntPtr CGGradientCreateWithColorComponents(IntPtr cs, double[] comp, double[] loc, long n);
        [DllImport(L)] public static extern void CGGradientRelease(IntPtr g);
        [DllImport(L)] public static extern void CGContextDrawLinearGradient(IntPtr c, IntPtr g, Pt a, Pt b, uint opt);
        [DllImport(L)] public static extern void CGContextSetTextMatrix(IntPtr c, Mat m);
        [DllImport(L)] public static extern void CGContextSetTextPosition(IntPtr c, double x, double y);
        public static readonly IntPtr RGB = CGColorSpaceCreateDeviceRGB();
    }

    public class Graphics : IDisposable
    {
        IntPtr c; float[] m = { 1, 0, 0, 1, 0, 0 };
        RectangleF? clip;
        public int Calls; public bool Outline;      // Outline = 字都按轮廓画（桌面那几层用；控制窗口里的字不动，还用系统的画法，小字更清楚）
        public SmoothingMode SmoothingMode { get; set; }
        public CompositingMode CompositingMode { get; set; }
        public TextRenderingHint TextRenderingHint { get; set; }
        public static Graphics FromImage(Image i)
        {
            var b = (Bitmap)i; var g = new Graphics();
            g.c = CG.CGBitmapContextCreate(b.Bits, b.Width, b.Height, 8, b.Width * 4, CG.RGB, 2 | (2 << 12));   // 预乘 ARGB，小端
            if (g.c == IntPtr.Zero) throw new Exception("建不了画布");
            CG.CGContextTranslateCTM(g.c, 0, b.Height); CG.CGContextScaleCTM(g.c, 1, -1);
            return g;
        }
        public void Dispose() { if (c != IntPtr.Zero) { CG.CGContextRelease(c); c = IntPtr.Zero; } }
        public void Flush(FlushIntention f) { }
        public GraphicsState Save() { var s = new GraphicsState(); s.M = (float[])m.Clone(); return s; }
        public void Restore(GraphicsState s) { m = (float[])s.M.Clone(); }
        public void ResetTransform() { m = new float[] { 1, 0, 0, 1, 0, 0 }; }
        public void TranslateTransform(float dx, float dy) { m[4] += m[0] * dx + m[2] * dy; m[5] += m[1] * dx + m[3] * dy; }
        public void ScaleTransform(float sx, float sy) { if (Math.Abs(sx) < 1e-6f || Math.Abs(sy) < 1e-6f) throw new ArgumentException("真 GDI+ 会报错：缩放为 0"); m[0] *= sx; m[1] *= sx; m[2] *= sy; m[3] *= sy; }
        public void RotateTransform(float deg)
        {
            double r = deg * Math.PI / 180; float cs = (float)Math.Cos(r), s = (float)Math.Sin(r);
            float a = m[0], b = m[1], cc = m[2], d = m[3];
            m[0] = a * cs + cc * s; m[1] = b * cs + d * s; m[2] = -a * s + cc * cs; m[3] = -b * s + d * cs;
        }
        public void SetClip(RectangleF r) { var p = new[] { new PointF(r.Left, r.Top), new PointF(r.Right, r.Bottom) }; float x0 = m[0] * p[0].X + m[4], y0 = m[3] * p[0].Y + m[5], x1 = m[0] * p[1].X + m[4], y1 = m[3] * p[1].Y + m[5]; clip = RectangleF.FromLTRB(Math.Min(x0, x1), Math.Min(y0, y1), Math.Max(x0, x1), Math.Max(y0, y1)); }
        public void ResetClip() { clip = null; }

        void Begin()
        {
            Calls++;
            foreach (var v in m) if (float.IsNaN(v) || float.IsInfinity(v)) throw new Exception("NaN/Infinity 变换");
            CG.CGContextSaveGState(c);
            if (clip.HasValue) { var r = clip.Value; CG.CGContextBeginPath(c); CG.CGContextAddRect(c, new CG.Rect(r.X, r.Y, r.Width, r.Height)); CG.CGContextClip(c); }
            CG.CGContextConcatCTM(c, new CG.Mat(m[0], m[1], m[2], m[3], m[4], m[5]));
            CG.CGContextSetShouldAntialias(c, SmoothingMode == SmoothingMode.AntiAlias);
            CG.CGContextSetBlendMode(c, CompositingMode == CompositingMode.SourceCopy ? 17 : 0);
            CG.CGContextBeginPath(c);
        }
        void End() { CG.CGContextRestoreGState(c); }
        static void Ck(params float[] v) { foreach (var x in v) if (float.IsNaN(x) || float.IsInfinity(x)) throw new Exception("NaN/Infinity 坐标"); else if (Math.Abs(x) > 1e7f) throw new Exception("坐标大得离谱 " + x); }
        void DoFill(Brush b, bool eo)
        {
            var sb = b as SolidBrush;
            if (sb != null)
            {
                CG.CGContextSetRGBFillColor(c, sb.Color.R / 255.0, sb.Color.G / 255.0, sb.Color.B / 255.0, sb.Color.A / 255.0);
                if (eo) CG.CGContextEOFillPath(c); else CG.CGContextFillPath(c);
                return;
            }
            var lg = (LinearGradientBrush)b;
            if (eo) CG.CGContextEOClip(c); else CG.CGContextClip(c);
            double a = lg.Ang * Math.PI / 180, cx = lg.R.X + lg.R.Width / 2, cy = lg.R.Y + lg.R.Height / 2, dx = Math.Cos(a) * lg.R.Width / 2, dy = Math.Sin(a) * lg.R.Height / 2;
            var gr = CG.CGGradientCreateWithColorComponents(CG.RGB, new[] { lg.C1.R / 255.0, lg.C1.G / 255.0, lg.C1.B / 255.0, lg.C1.A / 255.0, lg.C2.R / 255.0, lg.C2.G / 255.0, lg.C2.B / 255.0, lg.C2.A / 255.0 }, new[] { 0.0, 1.0 }, 2);
            CG.CGContextDrawLinearGradient(c, gr, new CG.Pt(cx - dx, cy - dy), new CG.Pt(cx + dx, cy + dy), 3); CG.CGGradientRelease(gr);
        }
        void SetPen(Pen p)
        {
            CG.CGContextSetRGBStrokeColor(c, p.Color.R / 255.0, p.Color.G / 255.0, p.Color.B / 255.0, p.Color.A / 255.0);
            CG.CGContextSetLineWidth(c, p.Width); CG.CGContextSetLineCap(c, p.StartCap == LineCap.Round ? 1 : 0); CG.CGContextSetLineJoin(c, p.LineJoin == LineJoin.Round ? 1 : 0);
        }
        void Pts(PointF[] p, bool close) { for (int i = 0; i < p.Length; i++) { Ck(p[i].X, p[i].Y); if (i == 0) CG.CGContextMoveToPoint(c, p[i].X, p[i].Y); else CG.CGContextAddLineToPoint(c, p[i].X, p[i].Y); } if (close) CG.CGContextClosePath(c); }
        void PathOf(GraphicsPath gp)
        {
            int k = 0; var p = gp.P;
            foreach (var o in gp.Op)
            {
                if (o == 'M') { Ck(p[k], p[k + 1]); CG.CGContextMoveToPoint(c, p[k], p[k + 1]); k += 2; }
                else if (o == 'L') { CG.CGContextAddLineToPoint(c, p[k], p[k + 1]); k += 2; }
                else if (o == 'C') { CG.CGContextAddCurveToPoint(c, p[k], p[k + 1], p[k + 2], p[k + 3], p[k + 4], p[k + 5]); k += 6; }
                else CG.CGContextClosePath(c);
            }
        }
        public void FillEllipse(Brush b, float x, float y, float w, float h) { Ck(x, y, w, h); Begin(); CG.CGContextAddEllipseInRect(c, new CG.Rect(x, y, w, h)); DoFill(b, false); End(); }
        public void DrawEllipse(Pen p, float x, float y, float w, float h) { Ck(x, y, w, h); Begin(); CG.CGContextAddEllipseInRect(c, new CG.Rect(x, y, w, h)); SetPen(p); CG.CGContextStrokePath(c); End(); }
        public void FillRectangle(Brush b, float x, float y, float w, float h) { Ck(x, y, w, h); if (w <= 0 || h <= 0) return; Begin(); CG.CGContextAddRect(c, new CG.Rect(x, y, w, h)); DoFill(b, false); End(); }
        public void FillPolygon(Brush b, PointF[] pts) { if (pts.Length < 3) throw new ArgumentException("真 GDI+ 会报错：多边形少于 3 点"); Begin(); Pts(pts, true); DoFill(b, true); End(); }
        public void DrawPolygon(Pen p, PointF[] pts) { if (pts.Length < 3) throw new ArgumentException("真 GDI+ 会报错：多边形少于 3 点"); Begin(); Pts(pts, true); SetPen(p); CG.CGContextStrokePath(c); End(); }
        public void DrawLines(Pen p, PointF[] pts) { if (pts.Length < 2) throw new ArgumentException("真 GDI+ 会报错：线少于 2 点"); Begin(); Pts(pts, false); SetPen(p); CG.CGContextStrokePath(c); End(); }
        public void DrawLine(Pen p, float x1, float y1, float x2, float y2) { DrawLines(p, new[] { new PointF(x1, y1), new PointF(x2, y2) }); }
        public void DrawArc(Pen p, float x, float y, float w, float h, float start, float sweep) { var gp = new GraphicsPath(); gp.AddArc(x, y, w, h, start, sweep); DrawPath(p, gp); }
        public void FillPath(Brush b, GraphicsPath gp) { Begin(); PathOf(gp); DoFill(b, gp.FillMode == FillMode.Alternate); End(); }
        public void DrawPath(Pen p, GraphicsPath gp) { Begin(); PathOf(gp); SetPen(p); CG.CGContextStrokePath(c); End(); }
        // 量宽度和画字要用同一个判断，不然靠左的字会对不齐。平时的缩放都是整齐的数（1、1.5、2……）
        bool Live { get { return Outline || Math.Abs(m[1]) + Math.Abs(m[2]) > 1e-4 || Math.Abs(m[0] - m[3]) > 1e-4 || Math.Abs(m[0] * 64 - Math.Round(m[0] * 64)) > .02; } }
        public SizeF MeasureString(string s, Font f, PointF o, StringFormat sf) { float w = 0, h = 0; foreach (var ln in s.Split('\n')) { var z = CGText.Measure(ln, f, Live); w = Math.Max(w, z.Width); h += z.Height; } return new SizeF(w, h); }
        public void DrawString(string s, Font f, Brush b, float x, float y, StringFormat sf)
        {
            Ck(x, y); var lines = s.Split('\n'); var all = MeasureString(s, f, PointF.Empty, sf);
            float yy = y - (sf.LineAlignment == StringAlignment.Center ? all.Height / 2 : (sf.LineAlignment == StringAlignment.Far ? all.Height : 0));
            bool live = Live;
            foreach (var ln in lines)
            {
                var z = CGText.Measure(ln, f, live); float xx = x - (sf.Alignment == StringAlignment.Center ? z.Width / 2 : (sf.Alignment == StringAlignment.Far ? z.Width : 0));
                Begin(); var sb = (SolidBrush)b; CG.CGContextSetRGBFillColor(c, sb.Color.R / 255.0, sb.Color.G / 255.0, sb.Color.B / 255.0, sb.Color.A / 255.0);
                if (live) CG.CGContextSetRGBStrokeColor(c, sb.Color.R / 255.0, sb.Color.G / 255.0, sb.Color.B / 255.0, sb.Color.A / 255.0);
                CGText.Draw(c, ln, f, xx, yy, live); End(); yy += z.Height;
            }
        }
    }
}

namespace CnyDesk { public static partial class Draw { static partial void LikeDesk(System.Drawing.Graphics paper, System.Drawing.Graphics desk) { paper.Outline = desk.Outline; } } }
