using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Knobly;

// Native Button interaction/accessibility, with lightweight themed drawing.
internal class SurfaceButton : Button
{
    internal Palette Palette { get; set; } = Palette.Create("Coffee", false);
    internal string Kind { get; set; } = "button";
    internal bool Dark { get; set; }
    private bool _hover;
    internal SurfaceButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; UseVisualStyleBackColor = false;
        Cursor = Cursors.Hand; TabStop = true;
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
        float scale = DeviceDpi / 96f;
        if (Kind != "link" || _hover) Art.Round(g, _hover ? Palette.Border : Palette.Field, 0, 0, Width, Height, 8*scale);
        if (Kind is "appearance" or "theme")
        {
            var state = g.Save(); g.TranslateTransform(Kind=="appearance" ? (Width-22*scale)/2 : 9*scale, (Height-22*scale)/2); g.ScaleTransform(scale,scale);
            using var pen = new Pen(Palette.Ink, 1.5f) { StartCap=LineCap.Round, EndCap=LineCap.Round, LineJoin=LineJoin.Round };
            if (Kind=="theme")
            {
                // Three swatches, in the active theme's own colors.
                Art.Circle(g,Palette.Logo,8,9,5); Art.Circle(g,Palette.Accent,15,9,5); Art.Circle(g,Palette.Face,11.5f,15,5);
                Art.Ring(g,Palette.Border,11.5f,15,5,1);
            }
            else if (Dark)
            {
                g.DrawEllipse(pen,7,7,8,8);
                for(int i=0;i<8;i++){double a=i*Math.PI/4; g.DrawLine(pen,11+7*(float)Math.Cos(a),11+7*(float)Math.Sin(a),11+9*(float)Math.Cos(a),11+9*(float)Math.Sin(a));}
            }
            else
            {
                using var path = new GraphicsPath(); path.AddBezier(14,3,2,2,1,18,13,19); path.AddBezier(13,19,17,19,20,16,20,13); path.AddBezier(20,13,13,16,8,10,14,3); g.DrawPath(pen,path);
            }
            g.Restore(state);
            if(Kind=="theme") TextRenderer.DrawText(g,Text,Font,new Rectangle((int)(36*scale),0,Math.Max(1,Width-(int)(40*scale)),Height),Palette.Ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
        }
        else TextRenderer.DrawText(g,Text,Font,ClientRectangle,Kind=="link"?Palette.Muted:Palette.Ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
        if(Focused && ShowFocusCues) { using var p=new Pen(Palette.Accent,1); using var outline=Art.Rounded(1,1,Width-2,Height-2,7*scale); g.DrawPath(p,outline); }
    }
}

internal sealed class ActionPicker : SurfaceButton
{
    internal List<string> Items { get; } = new();
    private string? _selected;
    private ContextMenuStrip? _menu;
    internal event EventHandler? SelectedIndexChanged;
    internal string? SelectedItem
    {
        get => _selected;
        set { if (_selected==value) return; _selected=value; Text=value??""; AccessibleDescription=Text; Invalidate(); SelectedIndexChanged?.Invoke(this,EventArgs.Empty); }
    }
    internal ActionPicker() { AccessibleRole=AccessibleRole.ComboBox; }
    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        _menu?.Dispose();
        var menu = new RoundedActionMenu(Palette) { Font=Font };
        int scalePadding = Math.Max(1, 8*DeviceDpi/96);
        menu.Padding = new Padding(scalePadding);
        foreach(string action in Items)
        {
            var item=new ToolStripMenuItem(action) { Checked=action==SelectedItem, ForeColor=Palette.Ink, BackColor=Palette.Panel, AutoSize=false, Size=new Size(Math.Max(Width-2*scalePadding,180*DeviceDpi/96),27*DeviceDpi/96) };
            item.Click += (_,_)=>SelectedItem=action; menu.Items.Add(item);
        }
        _menu=menu; menu.Show(this,new Point(0,Height+3));
    }
    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is Keys.Down or Keys.Up || base.IsInputKey(keyData);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if(e.KeyCode is Keys.Down or Keys.Up) { OnClick(EventArgs.Empty); e.Handled=true; e.SuppressKeyPress=true; } else base.OnKeyDown(e);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics; g.Clear(BackColor); g.SmoothingMode=SmoothingMode.AntiAlias;
        float s=DeviceDpi/96f;
        using var path=Art.Rounded(.5f,.5f,Width-1,Height-1,Height/2f);
        using var b=new SolidBrush(Palette.Panel); g.FillPath(b,path);
        using var pen=new Pen(Focused && ShowFocusCues?Palette.Accent:Palette.Border,1); g.DrawPath(pen,path);
        TextRenderer.DrawText(g,Text,Font,new Rectangle((int)(12*s),0,Math.Max(1,Width-(int)(38*s)),Height),Palette.Ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
        using var arrow=new Pen(Palette.Muted,1.4f*s){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
        float x=Width-15*s,y=Height/2f; g.DrawLines(arrow,new[]{new PointF(x-4*s,y-2*s),new PointF(x,y+2*s),new PointF(x+4*s,y-2*s)});
    }
    protected override void Dispose(bool disposing) { if(disposing) _menu?.Dispose(); base.Dispose(disposing); }
}

// Retain the native popup's keyboard navigation, outside-click dismissal and
// overflow scrolling, but draw and clip the action menu to our theme.
internal sealed class RoundedActionMenu : ContextMenuStrip
{
    internal RoundedActionMenu(Palette palette)
    {
        BackColor=palette.Panel; ForeColor=palette.Ink;
        ShowImageMargin=false; ShowCheckMargin=true; DropShadowEnabled=false;
        Renderer=new RoundedActionRenderer(palette);
    }
    private void UpdateShape()
    {
        if (Width < 2 || Height < 2) return;
        using var path=Art.Rounded(0,0,Width,Height,12*DeviceDpi/96f);
        Region=new Region(path);
    }
    protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); UpdateShape(); }
    protected override void OnOpened(EventArgs e) { UpdateShape(); base.OnOpened(e); }
}
internal sealed class RoundedActionRenderer : ToolStripProfessionalRenderer
{
    private readonly Palette _palette;
    internal RoundedActionRenderer(Palette palette) : base(new TrayColors(palette)) { _palette=palette; RoundedEdges=false; }
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using var brush=new SolidBrush(_palette.Panel);
        e.Graphics.FillRectangle(brush,e.AffectedBounds);
    }
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        var rect=e.ToolStrip.ClientRectangle;
        if(rect.Width<2||rect.Height<2) return;
        var g=e.Graphics; var old=g.Save(); g.SmoothingMode=SmoothingMode.AntiAlias;
        using var path=Art.Rounded(.5f,.5f,rect.Width-1,rect.Height-1,12*e.ToolStrip.DeviceDpi/96f);
        using var pen=new Pen(_palette.Border,1);g.DrawPath(pen,path);g.Restore(old);
    }
    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        var g=e.Graphics; var old=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
        if(e.Item.Selected||e.Item.Pressed)
        {
            Art.Round(g,_palette.Field,1,1,Math.Max(1,e.Item.Width-2),Math.Max(1,e.Item.Height-2),7);
        }
        g.Restore(old);
    }
    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        // A small theme-accent checkmark instead of a square native check tile.
        var g=e.Graphics; var old=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
        var r=e.ImageRectangle; float x=r.Left+r.Width/2f,y=r.Top+r.Height/2f;
        using var pen=new Pen(_palette.Accent,1.8f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
        g.DrawLines(pen,new[]{new PointF(x-4,y),new PointF(x-1,y+3),new PointF(x+5,y-4)});g.Restore(old);
    }
}

internal sealed class StartupCheck : CheckBox
{
    internal Palette Palette { get; set; } = Palette.Create("Coffee",false);
    internal StartupCheck(){ SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true); AutoSize=false; Cursor=Cursors.Hand; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics; g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias; float s=DeviceDpi/96f;
        if(Checked) { Art.Circle(g,Palette.Accent,11*s,Height/2f,9*s); using var p=new Pen(Palette.OnAccent,1.7f*s){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};float y=Height/2f;g.DrawLines(p,new[]{new PointF(6*s,y),new PointF(10*s,y+3*s),new PointF(16*s,y-4*s)}); }
        else Art.Ring(g,Palette.Muted,11*s,Height/2f,9*s,1*s);
        TextRenderer.DrawText(g,Text,Font,new Rectangle((int)(30*s),0,Width-(int)(30*s),Height),Palette.Ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
        if(Focused&&ShowFocusCues) ControlPaint.DrawFocusRectangle(g,ClientRectangle,Palette.Ink,BackColor);
    }
    protected override void OnCheckedChanged(EventArgs e){base.OnCheckedChanged(e);Invalidate();}
    protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
    protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
}
internal sealed class ThemeLine : Control
{
    internal Color LineColor { get; set; }
    internal ThemeLine(){TabStop=false;}
    protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(LineColor);}
}
