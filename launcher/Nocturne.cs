using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal static class Palette
{
    public static readonly Color Night = Color.FromArgb(15,20,35);
    public static readonly Color Surface = Color.FromArgb(25,32,52);
    public static readonly Color Light = Color.FromArgb(247,238,220);
    public static readonly Color Gold = Color.FromArgb(231,195,141);
    public static readonly Color Soft = Color.FromArgb(179,188,208);
    public static readonly Color Edge = Color.FromArgb(91,85,82);
    public static readonly Color Hover = Color.FromArgb(39,49,75);
}

internal sealed class Cover : Control
{
    public Bitmap Art;
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        e.Graphics.DrawImage(Art,ClientRectangle);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && Art != null) Art.Dispose();
        base.Dispose(disposing);
    }
}

// Small engraved rules around the section titles.
internal sealed class Ornament : Control
{
    protected override void OnPaint(PaintEventArgs e)
    {
        Gilding.Divider(e.Graphics,Width,Height);
    }
}

internal sealed class Seal : Control
{
    public Bitmap Logo;
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.ScaleTransform(Width/70f,Height/70f);
        using (var ring = new Pen(Palette.Gold))
        using (var fill = new LinearGradientBrush(new Rectangle(0,0,70,70),Color.Ivory,Palette.Gold,60f)) {
            g.DrawEllipse(ring,1,1,67,67);
            g.FillEllipse(fill,5,5,59,59);
            g.DrawImage(Logo,4,3,61,61);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && Logo != null) Logo.Dispose();
        base.Dispose(disposing);
    }
}

internal enum Finish { Launch, Outline, Picker, Link }

internal sealed class EngravedButton : Button
{
    public Finish Style;
    bool hot, pressed;

    public EngravedButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hot = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hot = pressed = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); pressed = true; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        bool launch = Style == Finish.Launch, picker = Style == Finish.Picker;
        bool glow = Enabled && hot && !pressed;
        var bounds = new Rectangle(0,0,Width-1,Height-1);
        Color text = !Enabled ? Palette.Soft : launch ? Palette.Night :
            picker || glow ? Palette.Light : Palette.Gold;
        g.Clear(BackColor);
        if (launch && Enabled) {
            g.Clear(pressed ? Color.FromArgb(235,190,38) :
                glow ? Color.FromArgb(255,224,73) : Color.Gold);
            Gilding.Vines(g,Width,Height);
        } else if (Style != Finish.Link) {
            g.Clear(glow ? Palette.Hover : picker ? Palette.Surface : Palette.Night);
            using (var edge = new Pen(glow || Style == Finish.Outline ? Palette.Gold : Palette.Edge))
                g.DrawRectangle(edge,bounds);
        }
        float scale = Height / (Style == Finish.Link ? 32f : picker ? 44f : 50f);
        int pad = (int)(16*scale);
        var rect = ClientRectangle;
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
        if (picker) {
            rect.Inflate(-pad,0);
            flags |= TextFormatFlags.Left;
            float cx = Width-pad-6*scale, cy = Height/2f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(Palette.Gold,1.5f*scale))
                g.DrawLines(pen,new [] {new PointF(cx-5*scale,cy-2*scale),new PointF(cx,cy+3*scale),
                    new PointF(cx+5*scale,cy-2*scale)});
        } else {
            if (launch) {
                rect.X += (int)(10*scale);
                int tw = TextRenderer.MeasureText(Text,Font).Width;
                float x = (Width-tw)/2f-15*scale, y = Height/2f;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var fill = new SolidBrush(text))
                    g.FillPolygon(fill,new [] {new PointF(x,y-6*scale),new PointF(x+10*scale,y),new PointF(x,y+6*scale)});
            }
            flags |= TextFormatFlags.HorizontalCenter;
        }
        TextRenderer.DrawText(g,Text,Font,rect,text,flags);
        if (Focused && ShowFocusCues) {
            bounds.Inflate(-5,-5);
            using (var pen = new Pen(text) { DashStyle = DashStyle.Dot }) g.DrawRectangle(pen,bounds);
        }
    }
}

internal sealed class NightMenu : ToolStripProfessionalRenderer
{
    public NightMenu() { RoundedEdges = false; }
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        using (var b = new SolidBrush(e.Item.Selected ? Palette.Hover : Palette.Surface))
            e.Graphics.FillRectangle(b,new Rectangle(Point.Empty,e.Item.Size));
    }
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        using (var pen = new Pen(Palette.Edge))
            e.Graphics.DrawRectangle(pen,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
    }
}
