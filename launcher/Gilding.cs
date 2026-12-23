using System;
using System.Drawing;
using System.Drawing.Drawing2D;

// The drawing units below are the form's dimensions at 96 dpi.
internal static class Gilding
{
    static readonly Color Brass = Color.FromArgb(178,140,83);

    static void Leaf(Graphics g, Brush fill, float x, float y, float angle, float length, float width)
    {
        var state = g.Save();
        g.TranslateTransform(x,y);
        g.RotateTransform(angle);
        g.ScaleTransform(length/12f,width/5f);
        using (var leaf = new GraphicsPath()) {
            leaf.AddBezier(0,0,3,-5,8,-2,12,0);
            leaf.AddBezier(12,0,7,0,4,5,0,0);
            g.FillPath(fill,leaf);
        }
        g.Restore(state);
    }

    static void Spark(Graphics g, Brush ink, float x, float y, float r)
    {
        var state = g.Save();
        g.TranslateTransform(x,y);
        g.ScaleTransform(r,r);
        g.FillPolygon(ink,new [] {new PointF(0,-1.4f),new PointF(.23f,-.22f),
            new PointF(1,0),new PointF(.23f,.22f),new PointF(0,1.4f),new PointF(-.23f,.22f),
            new PointF(-1,0),new PointF(-.23f,-.22f)});
        g.Restore(state);
    }

    static void Corner(Graphics g, Pen edge, Brush gold, Brush shadow)
    {
        // Reflected scrolls along the two adjacent edges.
        for (int i=0; i<2; i++) {
            var state = g.Save();
            if (i==1) {
                g.RotateTransform(90);
                g.ScaleTransform(1,-1);
            }
            g.DrawBezier(edge,13,41,14,12,64,12,56,29);
            g.DrawBezier(edge,56,29,52,37,40,30,47,25);
            g.FillEllipse(gold,45,23,4,4);
            g.DrawBezier(edge,30,23,59,4,79,32,103,14);
            Leaf(g,gold,25,27,2,15,6);
            Leaf(g,gold,28,25,-40,12,4);
            Leaf(g,shadow,60,18,34,16,7);
            Leaf(g,gold,68,19,19,15,4);
            Leaf(g,gold,77,19,0,14,4);
            g.FillEllipse(gold,97,20,2,2);
            g.Restore(state);
        }
        Spark(g,gold,13,13,5.8f);
        Leaf(g,gold,25,25,45,14,6);
        Leaf(g,shadow,22,27,65,11,4);
        Leaf(g,shadow,27,22,25,11,4);
    }

    public static void Frame(Graphics g, int left, int top, int height)
    {
        var state = g.Save();
        g.TranslateTransform(left,top);
        g.ScaleTransform(height/612f,height/612f);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var rule = new Pen(Color.FromArgb(118,96,68),.8f))
        using (var edge = new Pen(Brass,1f))
        using (var gold = new SolidBrush(Palette.Gold))
        using (var shadow = new SolidBrush(Color.FromArgb(105,127,183))) {
            g.DrawRectangle(rule,13,13,486,586);
            for (int i=0; i<4; i++) {
                var corner = g.Save();
                bool right = i%2==1, lower = i>=2;
                g.TranslateTransform(right ? 512 : 0, lower ? 612 : 0);
                g.ScaleTransform(right ? -1 : 1, lower ? -1 : 1);
                Corner(g,edge,gold,shadow);
                g.Restore(corner);
            }
            foreach (int x in new [] {13,499}) {
                g.DrawPolygon(edge,new [] {new Point(x,287),new Point(x-5,306),new Point(x,325),new Point(x+5,306)});
                Spark(g,gold,x,306,4);
                g.FillEllipse(gold,x-1.5f,275,3,3);
                g.FillEllipse(gold,x-1.5f,334,3,3);
            }
            // Pendants under the two window controls.
            g.DrawLine(rule,419,70,419,80);
            g.DrawLine(rule,455,70,455,91);
            Spark(g,gold,419,82,3.5f);
            Spark(g,gold,455,92,5);
            Spark(g,shadow,438,93,2.8f);
            g.FillEllipse(gold,434,77,2,2);
            g.FillEllipse(gold,424,97,2,2);
        }
        g.Restore(state);
    }

    public static void Divider(Graphics g, int width, int height)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(width/2f,height/2f);
        g.ScaleTransform(height/18f,height/18f);
        float r = 9f*width/height;
        using (var muted = new Pen(Palette.Edge))
        using (var pen = new Pen(Brass,.85f))
        using (var gold = new SolidBrush(Palette.Gold)) {
            Spark(g,gold,0,0,6.5f);
            for (int i=0; i<2; i++) {
                g.DrawLine(muted,52,0,r-6,0);
                Spark(g,gold,r-4,0,3.2f);
                g.DrawBezier(pen,6,0,18,-13,41,10,52,0);
                g.DrawBezier(pen,6,0,18,13,41,-10,52,0);
                Leaf(g,gold,10,0,0,13,5);
                Leaf(g,gold,26,-2,-14,14,3.5f);
                Leaf(g,gold,26,2,14,14,3.5f);
                g.FillEllipse(gold,52,-1.6f,3.2f,3.2f);
                g.ScaleTransform(-1,1);
            }
        }
    }

    public static void Vines(Graphics g, float width, float height)
    {
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(width/251f,height/50f);
        using (var stem = new Pen(Color.FromArgb(126,81,24),1.1f))
        using (var leaf = new SolidBrush(Color.FromArgb(105,70,23))) {
            for (int i=0; i<2; i++) {
                g.DrawBezier(stem,53,1,45,17,29,-1,16,13);
                g.DrawBezier(stem,16,13,2,29,25,42,26,25);
                g.DrawBezier(stem,26,25,26,19,18,19,19,24);
                g.DrawBezier(stem,4,1,28,12,0,29,14,45);
                Leaf(g,leaf,42,7,26,11,4.5f);
                Leaf(g,leaf,32,7,52,12,5);
                Leaf(g,leaf,25,9,80,8,4);
                Leaf(g,leaf,11,13,141,11,5);
                Leaf(g,leaf,10,22,120,10,4);
                Leaf(g,leaf,17,31,52,12,5);
                Leaf(g,leaf,12,40,38,10,4);
                Spark(g,leaf,39,23,3.5f);
                g.FillEllipse(leaf,17.5f,22.5f,3,3);
                g.TranslateTransform(251,0);
                g.ScaleTransform(-1,1);
            }
        }
        g.Restore(state);
    }
}
