using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Mac Blue Apple")]
[assembly: AssemblyDescription("Windows launcher for Mac-Blue-Apple")]
#if VMWARE
[assembly: AssemblyVersion("2.1.0.0")]
#else
[assembly: AssemblyVersion("2.0.0.0")]
#endif
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Test-Standalone")]

internal sealed partial class Launcher : Form
{
    static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Mac-Blue-Apple");
    static bool Windows { get { return Environment.OSVersion.Platform == PlatformID.Win32NT; } }
    static string Typeface { get { return Windows ? "Microsoft YaHei UI" : "Noto Sans CJK SC"; } }
    readonly Cover cover;
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();

    [DllImport("user32.dll")]
    static extern bool ReleaseCapture();

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

    protected override CreateParams CreateParams
    {
        get {
            var cp = base.CreateParams;
            // Keep the taskbar minimize/restore behavior without a native caption.
            const int WS_MINIMIZEBOX = 0x20000, WS_SYSMENU = 0x80000, WS_CAPTION = 0xc00000;
            if (Windows && FormBorderStyle == FormBorderStyle.None)
                cp.Style = (cp.Style | WS_MINIMIZEBOX | WS_SYSMENU) & ~WS_CAPTION;
            return cp;
        }
    }

    void DragWindow(object sender, MouseEventArgs e)
    {
        if (!Windows || e.Button != MouseButtons.Left || WindowState != FormWindowState.Normal) return;
        const int WM_NCLBUTTONDOWN = 0x00a1, HTCAPTION = 2;
        var screen = ((Control)sender).PointToScreen(e.Location);
        int packed = (screen.X & 0xffff) | (screen.Y << 16);
        ReleaseCapture();
        SendMessage(Handle,WM_NCLBUTTONDOWN,(IntPtr)HTCAPTION,(IntPtr)packed);
    }

    [STAThread]
    static void Main()
    {
        if (!Windows || !Environment.Is64BitProcess) {
            MessageBox.Show("请在 Windows 11 x64 中运行。");
            return;
        }
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        bool first;
        using (var mutex = new Mutex(true, @"Local\MacBlueApple-" + Edition, out first)) {
            if (!first) {
                MessageBox.Show("这个版本的启动器已打开。请切换至已有窗口。");
                return;
            }
            try { Application.Run(new Launcher()); }
            catch (Exception e) { MessageBox.Show(e.Message, "Mac Blue Apple"); }
            finally { mutex.ReleaseMutex(); }
        }
    }

    static Label Caption(Control parent, string text, int x, int y, int w, int h, float size,
                         Color color, bool bold = false, string face = null)
    {
        var label = new Label {
            Text = text, Bounds = new Rectangle(x,y,w,h), ForeColor = color,
            TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false,
            Font = new Font(face ?? Typeface,size,bold ? FontStyle.Bold : FontStyle.Regular)
        };
        parent.Controls.Add(label);
        return label;
    }

    EngravedButton ActionButton(Control parent, string text, int x, int y, int w, int h,
                                Finish style, EventHandler click)
    {
        var button = new EngravedButton {
            Text = text, Bounds = new Rectangle(x,y,w,h), Style = style,
            Font = new Font(Typeface,style == Finish.Link ? 10 : 11,
                            style == Finish.Launch ? FontStyle.Bold : FontStyle.Regular)
        };
        button.Click += delegate(object sender, EventArgs e) {
            try { click(sender,e); }
            catch (Exception ex) { MessageBox.Show(this,ex.Message,"Mac Blue Apple",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
        };
        parent.Controls.Add(button);
        return button;
    }

    static Bitmap Artwork(string name)
    {
        using (var stream = Resource(name))
        using (var source = Image.FromStream(stream)) return new Bitmap(source);
    }

    public Launcher()
    {
        SuspendLayout();
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96,96);
        FormBorderStyle = FormBorderStyle.None;
        ClientSize = new Size(920,612);
        BackColor = Palette.Night;
        Font = new Font(Typeface,10);
        Text = "Mac Blue Apple   ·   " + Edition;
        ShowInTaskbar = true;
        MaximizeBox = false;
        AutoScroll = false;
        StartPosition = FormStartPosition.CenterScreen;
        if (Windows) Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        cover = new Cover {
            Bounds = new Rectangle(0,0,408,612), Art = Artwork("Nocturne.png"), TabStop = false
        };
        Controls.Add(cover);
        DoubleBuffered = true;
        Controls.Add(new Seal(Artwork("Blue.png")) { Bounds = new Rectangle(451,34,70,70) });
        Caption(this,"Mac Blue Apple",537,29,267,50,23,Palette.Light,false,Windows ? "Georgia" : "DejaVu Serif");
        Caption(this,Subtitle,541,77,266,26,10,Palette.Gold);
        Controls.Add(new Ornament { Bounds = new Rectangle(451,118,426,18) });
        foreach (Control art in Controls) art.MouseDown += DragWindow;
        MouseDown += delegate(object sender,MouseEventArgs e) {
            if (e.Y < cover.Height * .22) DragWindow(sender,e);
        };

        BuildControls();
        // These stay accessible on both pages, even while a script is running.
        ActionButton(this,"",810,36,34,34,Finish.Minimize,
            delegate { WindowState = FormWindowState.Minimized; }).AccessibleName = "最小化";
        ActionButton(this,"",846,36,34,34,Finish.Close,
            delegate { Close(); }).AccessibleName = "关闭启动器";
        ResumeLayout(true);
    }

    static Stream Resource(string name)
    {
        var stream = typeof(Launcher).Assembly.GetManifestResourceStream(name);
        if (stream == null) throw new IOException("缺少内置文件 " + name);
        return stream;
    }

    static void Extract(string directory, string name)
    {
        using (var source = Resource(name))
        using (var file = new FileStream(Path.Combine(directory,name),FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
            source.CopyTo(file);
        }
    }

    public static string ExportTools()
    {
        string dir = Path.Combine(Root,"Tools",Edition + "-" + typeof(Launcher).Module.ModuleVersionId.ToString("N"));
        Directory.CreateDirectory(dir);
        foreach (var name in Files) {
            string path = Path.Combine(dir,name);
            if (!File.Exists(path)) Extract(dir,name);
            else {
                using (var src = Resource(name))
                using (var data = new MemoryStream()) {
                    src.CopyTo(data);
                    if (!File.ReadAllBytes(path).SequenceEqual(data.ToArray()))
                        throw new IOException("文件已更改，请先移走再重试：" + path);
                }
            }
        }
        return dir;
    }

    static void Open(string target)
    {
        Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (cover != null) Gilding.Frame(e.Graphics,cover.Right,cover.Top,cover.Height);
    }

    static void FitFonts(Control parent, float ratio)
    {
        foreach (Control c in parent.Controls) {
            if (c is Label || c is Button)
                c.Font = new Font(c.Font.FontFamily,c.Font.Size*ratio,c.Font.Style);
            if (c.HasChildren) FitFonts(c,ratio);
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var area = Screen.FromControl(this).WorkingArea;
        if (Height > area.Height || Width > area.Width) {
            // Fit the entire window, including the two buttons, without native scroll bars.
            float ratio = Math.Min((float)area.Width/Width,(float)area.Height/Height);
            Scale(new SizeF(ratio,ratio));
            FitFonts(this,ratio);
            CenterToScreen();
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        DisposeControls();
        base.OnFormClosed(e);
    }
}
