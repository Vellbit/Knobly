using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Knobly;

internal sealed record Palette(bool Dark, Color Bg, Color Panel, Color Field, Color Ink, Color Muted, Color Border, Color Accent, Color OnAccent, Color Logo, Color Face, Color Rim, Color Off, Color Green)
{
    internal static bool SystemDark()
    {
        try { return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is int value && value == 0; }
        catch { return false; }
    }
    internal static Palette Create(string name, bool dark)
    {
        string[] colors = (name, dark) switch
        {
            ("Slate", false) => new[] {"E8EDF4","F9FBFE","EFF3F8","26354A","66758A","D7DFEA","3868C5","FFFFFF","354963","CFDCEA","92A6C0","202D40"},
            ("Slate", true) => new[] {"151B24","202936","293546","E7EDF7","A2B0C4","384659","83ADFA","14253E","354963","CFDCEA","92A6C0","202D40"},
            ("Lavender", false) => new[] {"EEE9F5","FCFAFF","F1EDF7","382E48","786B8B","DED5EA","7559B8","FFFFFF","524065","E3D6F0","AD97C5","32273E"},
            ("Lavender", true) => new[] {"1C1827","292235","362D45","EEE6F9","B6A7CC","473B58","B49AF0","291B42","524065","E3D6F0","AD97C5","32273E"},
            ("Graphite", false) => new[] {"EAEAEA","FCFCFC","F0F0F0","242424","696969","D9D9D9","343434","FFFFFF","393939","DDDDDD","999999","202020"},
            ("Graphite", true) => new[] {"121212","1E1E1E","292929","F2F2F2","A5A5A5","393939","D8D8D8","181818","393939","DDDDDD","999999","202020"},
            (_, true) => new[] {"1D1815","29211D","352C26","F0E3D4","B4A194","473A31","88AFE3","16253A","49392E","E2D2BC","BBA58B","30241D"},
            _ => new[] {"EFE8DE","FCF9F4","F1EBE3","392C23","78695E","DCCFC1","426EAA","FFFFFF","49392E","E2D2BC","BBA58B","30241D"}
        };
        Color C(int i) => ColorTranslator.FromHtml("#" + colors[i]);
        return new(dark,C(0),C(1),C(2),C(3),C(4),C(5),C(6),C(7),C(8),C(9),C(10),C(11),ColorTranslator.FromHtml(dark ? "#62D98B" : "#218A4C"));
    }
}
internal static class Art
{
    internal static GraphicsPath Rounded(float x,float y,float w,float h,float r)
    {
        var p = new GraphicsPath(); float d = Math.Min(Math.Min(w,h),r*2);
        p.AddArc(x,y,d,d,180,90); p.AddArc(x+w-d,y,d,d,270,90); p.AddArc(x+w-d,y+h-d,d,d,0,90); p.AddArc(x,y+h-d,d,d,90,90); p.CloseFigure(); return p;
    }
    internal static void Round(Graphics g, Color color,float x,float y,float w,float h,float r)
    { using var p=Rounded(x,y,w,h,r); using var b=new SolidBrush(color); g.FillPath(b,p); }
    internal static void Circle(Graphics g, Color color,float x,float y,float r)
    { using var b=new SolidBrush(color); g.FillEllipse(b,x-r,y-r,r*2,r*2); }
    internal static void Ring(Graphics g, Color color,float x,float y,float r,float width)
    { using var p=new Pen(color,width); g.DrawEllipse(p,x-r,y-r,r*2,r*2); }
}
internal sealed class ThemeCard : Panel
{
    internal Palette Palette { get; set; } = Palette.Create("Coffee",false);
    internal bool ShowRowDividers { get; set; }
    internal ThemeCard() { DoubleBuffered=true; ResizeRedraw=true; }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        float scale=DeviceDpi/96f; using var path=Art.Rounded(.5f,.5f,Width-1,Height-1,12*scale);
        using var b=new SolidBrush(Palette.Panel); using var p=new Pen(Palette.Border,1); e.Graphics.FillPath(b,path); e.Graphics.DrawPath(p,path);
        if(ShowRowDividers) { e.Graphics.DrawLine(p,15*scale,99*scale,Width-16*scale,99*scale); e.Graphics.DrawLine(p,15*scale,165*scale,Width-16*scale,165*scale); }
    }
}
internal sealed class ThemeToggle : CheckBox
{
    internal Palette Palette { get; set; } = Palette.Create("Coffee",false);
    internal ThemeToggle()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        AutoSize=false; Text=""; Cursor=Cursors.Hand;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics; g.Clear(BackColor); g.SmoothingMode=SmoothingMode.AntiAlias;
        var state=g.Save(); g.ScaleTransform(Width/65f,Height/29f);
        bool on=Checked && Enabled;
        Art.Round(g,on?Palette.Accent:Palette.Border,1,1,63,27,13.5f);
        Art.Circle(g,on?Palette.OnAccent:Palette.Panel,on?49:16,14.5f,10);
        using var f=new Font("Segoe UI Semibold",9,GraphicsUnit.Pixel);
        using var b=new SolidBrush(on?Palette.OnAccent:Palette.Ink); using var fmt=new StringFormat { Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center };
        g.DrawString(on?"ON":"OFF",f,b,new RectangleF(on?4:29,0,28,29),fmt); g.Restore(state);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g,ClientRectangle,Palette.Ink,BackColor);
    }
    protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
}
internal sealed class KnobMark : Control
{
    internal Palette Palette { get; set; } = Palette.Create("Coffee",false);
    internal bool Active { get; set; }
    internal KnobMark() { DoubleBuffered=true; ResizeRedraw=true; TabStop=false; }
    protected override void OnPaint(PaintEventArgs e) { e.Graphics.Clear(BackColor); Draw(e.Graphics,Width,Height,Palette,Active); }
    private static void Draw(Graphics g,int w,int h,Palette p,bool active)
    {
        g.SmoothingMode=SmoothingMode.AntiAlias; var state=g.Save(); g.ScaleTransform(w/100f,h/100f);
        Art.Round(g,p.Logo,2,2,96,96,25); Art.Circle(g,p.Off,50,51,31); Art.Circle(g,p.Face,50,47,29); Art.Ring(g,p.Rim,50,47,29,2);
        Art.Ring(g,Color.FromArgb(166,Color.White),50,47,23,1.5f);
        using(var pen=new Pen(p.Logo,4){StartCap=LineCap.Round,EndCap=LineCap.Round}) g.DrawLine(pen,50,23,50,32);
        if(active){ Art.Circle(g,Color.FromArgb(31,101,244,151),50,86,7); Art.Circle(g,Color.FromArgb(64,101,244,151),50,86,4.5f); }
        Art.Circle(g,active?Color.FromArgb(121,245,164):p.Off,50,86,2.7f); g.Restore(state);
    }
    internal static Icon? CreateIcon(Palette p,bool active)
    {
        using var bmp=new Bitmap(32,32,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using(var g=Graphics.FromImage(bmp)) { g.Clear(Color.Transparent); Draw(g,32,32,p,active); if(active) Art.Circle(g,Color.FromArgb(121,245,164),16,27.5f,1.5f); }
        IntPtr h=bmp.GetHicon(); if(h==IntPtr.Zero)return null;
        try { using var temp=Icon.FromHandle(h); return (Icon)temp.Clone(); } finally { DestroyIcon(h); }
    }
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr h);
}
internal sealed class DirectionMark : Control
{
    private readonly string _kind;
    internal Palette Palette { get; set; }=Palette.Create("Coffee",false);
    internal DirectionMark(string kind) { _kind=kind; DoubleBuffered=true; ResizeRedraw=true; TabStop=false; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;var state=g.Save();g.ScaleTransform(Width/36f,Height/36f);
        Art.Round(g,Palette.Field,0,0,36,36,8);
        using var pen=new Pen(Palette.Ink,1.65f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
        if(_kind=="press")
        {
            // Reference circle-dot: one outline and one solid center.
            Art.Ring(g,Palette.Ink,18,18,7.3f,1.55f);
            Art.Circle(g,Palette.Ink,18,18,4.5f);
        }
        else
        {
            // A conventional clockwise refresh glyph, mirrored for CCW.
            // Circle opens on the right; its upper-right end meets an L-shaped head.
            if (_kind=="ccw") { g.TranslateTransform(36,0); g.ScaleTransform(-1,1); }
            const float r=7.3f;
            g.DrawArc(pen,18-r,18-r,r*2,r*2,8,307);
            float tipX=24.7f,tipY=14.3f;
            g.DrawLine(pen,18+r*.70710678f,18-r*.70710678f,tipX,tipY);
            g.DrawLines(pen,new[]{new PointF(tipX,tipY-4.3f),new PointF(tipX,tipY),new PointF(tipX-4.3f,tipY)});
        }
        g.Restore(state);
    }
}
internal sealed class StatusDot : Control
{
    internal Color DotColor { get; set; }=Color.Gray;
    internal StatusDot(){DoubleBuffered=true;TabStop=false;}
    protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(BackColor);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;Art.Circle(e.Graphics,DotColor,Width/2f,Height/2f,Math.Min(Width,Height)*.4f);}
}
internal sealed class TrayColors : ProfessionalColorTable
{
    private readonly Palette p;
    internal TrayColors(Palette palette){p=palette;UseSystemColors=false;}
    public override Color ToolStripDropDownBackground=>p.Panel;
    public override Color ImageMarginGradientBegin=>p.Panel;
    public override Color ImageMarginGradientMiddle=>p.Panel;
    public override Color ImageMarginGradientEnd=>p.Panel;
    public override Color MenuItemSelected=>p.Field;
    public override Color MenuItemBorder=>p.Border;
    public override Color MenuBorder=>p.Border;
    public override Color SeparatorDark=>p.Border;
    public override Color SeparatorLight=>p.Panel;
}
