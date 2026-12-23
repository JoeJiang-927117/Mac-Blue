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
    readonly Bitmap logo;
    readonly RectangleF logoBounds;
    Bitmap rendered;

    public Seal(Bitmap logo)
    {
        this.logo = logo;
        logoBounds = CenteredBounds(logo);
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    // Center the visible emblem (including its leaf), ignoring transparent padding.
    static RectangleF CenteredBounds(Bitmap image)
    {
        int left = image.Width, top = image.Height, right = 0, bottom = 0;
        for (int y=0; y<image.Height; y++) {
            for (int x=0; x<image.Width; x++) {
                if (image.GetPixel(x,y).A < 128) continue;
                left = Math.Min(left,x);
                right = Math.Max(right,x+1);
                top = Math.Min(top,y);
                bottom = Math.Max(bottom,y+1);
            }
        }
        if (right <= left) throw new ArgumentException("Logo contains no visible pixels.");
        float scale = 43f/Math.Max(right-left,bottom-top);
        return new RectangleF(35f-(left+right)*scale/2,35f-(top+bottom)*scale/2,
                              image.Width*scale,image.Height*scale);
    }

    // Opposing reflections on the polished outer lip and the inner bevel.
    static LinearGradientBrush Metal(float angle)
    {
        var brush = new LinearGradientBrush(new RectangleF(0,0,70,70),Color.White,Color.Black,angle);
        brush.InterpolationColors = new ColorBlend {
            Positions = new [] { 0f, .17f, .26f, .34f, .47f, .57f, .68f, .76f, .88f, 1f },
            Colors = new [] {
                Color.FromArgb(100,62,30), Color.FromArgb(241,195,119), Color.FromArgb(255,251,218),
                Color.FromArgb(221,167,87), Color.FromArgb(119,75,36), Color.FromArgb(244,201,132),
                Color.FromArgb(255,242,200), Color.FromArgb(211,152,77), Color.FromArgb(93,54,26),
                Color.FromArgb(235,187,114)
            }
        };
        return brush;
    }

    static void Disc(Graphics g, Brush brush, float inset)
    {
        g.FillEllipse(brush,inset,inset,70-2*inset,70-2*inset);
    }

    void PaintSeal(Graphics g, int size)
    {
        g.Clear(Palette.Night);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.ScaleTransform(size/70f,size/70f);
        using (var lip = Metal(128))
        using (var band = Metal(43))
        using (var bevel = Metal(308))
        using (var inset = new SolidBrush(Color.FromArgb(82,49,24)))
        using (var ivory = new LinearGradientBrush(new RectangleF(7,7,56,56),
                Color.FromArgb(255,252,232),Color.FromArgb(241,207,156),58f)) {
            Disc(g,lip,0.8f);
            Disc(g,bevel,1.55f);
            Disc(g,inset,2.35f);
            Disc(g,band,2.85f);

            // Fine paired cuts catch light on only one edge of each groove.
            var state = g.Save();
            g.TranslateTransform(35,35);
            using (var shade = new Pen(Color.FromArgb(106,77,38,14),.36f))
            using (var light = new Pen(Color.FromArgb(156,255,253,218),.34f)) {
                for (int i=0; i<72; ++i) {
                    g.DrawLine(shade,-.52f,-31.98f,.46f,-29.85f);
                    g.DrawLine(light,-.15f,-31.98f,.83f,-29.85f);
                    g.RotateTransform(5);
                }
            }
            g.Restore(state);
            Disc(g,inset,5.25f);
            Disc(g,lip,5.75f);
            Disc(g,bevel,6.42f);
            Disc(g,inset,7.2f);
            Disc(g,ivory,7.8f);
            g.DrawImage(logo,logoBounds);
        }
    }

    Bitmap Render(int size)
    {
        // Resolve the logo and all concentric edges together on the final pixel grid.
        int samples = Math.Max(2,Math.Min(8,560/size));
        using (var high = new Bitmap(size*samples,size*samples)) {
            using (var g = Graphics.FromImage(high)) PaintSeal(g,high.Width);
            var result = new Bitmap(size,size);
            using (var g = Graphics.FromImage(result)) {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(high,new Rectangle(0,0,size,size),0,0,high.Width,high.Height,GraphicsUnit.Pixel);
            }
            return result;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        int side = Math.Min(ClientSize.Width,ClientSize.Height);
        if (side <= 0) return;
        if (rendered == null || rendered.Width != side) {
            if (rendered != null) rendered.Dispose();
            rendered = Render(side);
        }
        e.Graphics.DrawImageUnscaled(rendered,(Width-side)/2,(Height-side)/2);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) {
            if (rendered != null) rendered.Dispose();
            logo.Dispose();
        }
        base.Dispose(disposing);
    }
}

internal enum Finish { Launch, Outline, Picker, Link, Minimize, Close }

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

    void DrawWindowButton(Graphics g)
    {
        bool close = Style == Finish.Close;
        bool highlight = hot || (Focused && ShowFocusCues);
        g.Clear(Palette.Night);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(Width/2f,Height/2f);
        float scale = Math.Min(Width,Height)/34f;
        g.ScaleTransform(scale,scale);
        var face = highlight ? (close ? Color.FromArgb(128,45,51) : Palette.Hover) : Palette.Surface;
        using (var fill = new SolidBrush(pressed ? Palette.Night : face))
        using (var ring = new LinearGradientBrush(new Rectangle(-14,-14,28,28),Palette.Light,
                      highlight ? Palette.Gold : Color.FromArgb(154,108,57),70f))
        using (var edge = new Pen(ring,highlight ? 1.6f : 1f))
        using (var glyph = new Pen(highlight ? Color.White : Palette.Gold,1.65f)) {
            g.FillEllipse(fill,-13,-13,26,26);
            g.DrawEllipse(edge,-13,-13,26,26);
            glyph.StartCap = glyph.EndCap = LineCap.Round;
            if (close) {
                g.DrawLine(glyph,-4,-4,4,4);
                g.DrawLine(glyph,4,-4,-4,4);
            } else g.DrawLine(glyph,-5,0,5,0);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        if (Style == Finish.Minimize || Style == Finish.Close) {
            DrawWindowButton(g);
            return;
        }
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
