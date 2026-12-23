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
[assembly: AssemblyVersion("1.1.4.0")]

internal sealed class Launcher : Form
{
#if GPU
    const string Edition = "GPU";
    const string Script = "TryGPU.ps1";
    const string Subtitle = "GPU   /   macOS Tahoe 26.4   ·   Beta";
    const string Guide = "26.4 离线安装。首次进入桌面并关机后，点击「完成安装并联网」。";
    const string Shortcut = "释放快捷键     Ctrl + Alt + Win";
    const string Note = "关机后可保存设置。实际帧率受屏幕和显卡性能限制。";
    const string Login = "可在系统设置中尝试登录，兼容性尚未验证。";
    static readonly string[] Modes = {
        "保留已有设置   ·   首次使用自动全屏", "全屏   ·   自动刷新率", "全屏   ·   60 Hz",
        "全屏   ·   120 Hz 上限", "窗口   ·   1600 × 900    /    60 Hz", "窗口   ·   1600 × 1000    /    60 Hz"
    };
    static readonly string[] ProfileKeys = { "Keep", "Native", "Steady", "High", "Wide", "Tall" };
    static readonly string[] Files = { "AppleAccount.command", "Terminal.command", "FrameTest.html", "GPU.md", "README.md" };
#else
    const string Edition = "VMware";
    const string Script = "Setup.ps1";
    const string Subtitle = "VMWARE   /   macOS Sequoia 15";
    const string Guide = "请先确认 Apple 许可，启动时留意 PowerShell 窗口。";
    const string Shortcut = "切换全屏     Ctrl + Alt + Enter";
    const string Note = "安装 VMware Tools 后可自动适应屏幕分辨率。";
    const string Login = "OC4VM 不支持系统登录，请在 Mac 上创建本地用户。";
    static readonly string[] Modes = { "全屏启动", "普通窗口" };
    static readonly string[] Files = { "AppleAccount.command", "Terminal.command", "Smooth.command", "FrameTest.html", "README.md", "GPU.md" };
#endif
    static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Mac-Blue-Apple");
    static bool Windows { get { return Environment.OSVersion.Platform == PlatformID.Win32NT; } }
    static string Typeface { get { return Windows ? "Microsoft YaHei UI" : "Noto Sans CJK SC"; } }
    readonly EngravedButton mode;
    readonly Cover cover;
    public ContextMenuStrip ModeMenu { get; private set; }
    readonly Panel account;
    int selected;
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly Panel controls;
    readonly Label status;
    Process child;
    string jobDir;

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

    public int ModeIndex {
        get { return selected; }
        set { mode.Text = Modes[value]; selected = value; }
    }

    void SelectMode(object sender, EventArgs e)
    {
        var menu = new ContextMenuStrip {
            ShowImageMargin = false, Font = mode.Font, BackColor = Palette.Surface, Renderer = new NightMenu()
        };
        for (int i=0; i<Modes.Length; i++) {
            int index = i;
            var item = new ToolStripMenuItem((i == selected ? "  ✓   " : "       ") + Modes[i]) {
                ForeColor = i == selected ? Palette.Gold : Palette.Light, AutoSize = false,
                Size = new Size(mode.Width-3,mode.Height)
            };
            item.Click += delegate { ModeIndex = index; mode.Focus(); };
            menu.Items.Add(item);
        }
        ModeMenu = menu;
        menu.Closed += delegate {
            ModeMenu = null;
            if (IsHandleCreated) BeginInvoke((MethodInvoker)delegate { menu.Dispose(); });
        };
        menu.Show(mode,new Point(0,mode.Height));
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
            if (e.Y < controls.Top) DragWindow(sender,e);
        };

        controls = new Panel { Bounds = new Rectangle(451,145,426,213) };
        Controls.Add(controls);
        Caption(controls,"显示模式",0,0,145,29,11,Palette.Light,true);
        Caption(controls,Shortcut,144,0,282,29,9.5f,Palette.Soft).TextAlign = ContentAlignment.MiddleRight;
        mode = ActionButton(controls,Modes[0],0,37,426,44,Finish.Picker,SelectMode);
        mode.AccessibleName = "显示模式";
        mode.KeyDown += delegate(object sender,KeyEventArgs e) {
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up) {
                SelectMode(sender,e);
                e.Handled = true;
            }
        };
        Caption(controls,Note,0,86,426,31,9.5f,Palette.Soft);
        ActionButton(controls,"启动 macOS",0,125,251,50,Finish.Launch,delegate { Run("Start"); });
        ActionButton(controls,"环境检查",264,125,162,50,Finish.Outline,delegate { Run("Check"); });
#if GPU
        ActionButton(controls,"兼容启动",0,181,114,32,Finish.Link,delegate { Run("Compat"); });
        ActionButton(controls,"管理虚拟机",118,181,132,32,Finish.Link,delegate { Run("Manage"); });
        ActionButton(controls,"完成安装并联网",254,181,172,32,Finish.Link,delegate { Run("Eject"); });
#else
        ActionButton(controls,"Workstation Pro 17.6+  安装指引   ↗",59,181,308,32,Finish.Link,
            delegate { Open("https://knowledge.broadcom.com/external/article/368667/"); });
#endif
        Controls.Add(new Ornament { Bounds = new Rectangle(451,369,426,18) });
        Caption(this,"Apple 账号",451,403,258,29,11.5f,Palette.Light,true);
        ActionButton(this,"登录说明   ›",761,401,116,32,Finish.Link,delegate { ShowAccount(true); });
        Caption(this,Login,451,435,426,23,9.5f,Palette.Soft);
        Controls.Add(new Panel { Bounds = new Rectangle(451,475,426,1), BackColor = Palette.Edge });
        Caption(this,"Terminal 与开发工具",451,491,310,29,11.5f,Palette.Light,true);
        ActionButton(this,"打开目录   ›",761,489,116,32,Finish.Link,delegate { Open(ExportTools()); });
        Caption(this,"复制到 Mac 里使用。含终端、Agent 环境检查及帧间隔测试。",451,523,426,24,9.5f,Palette.Soft);
        status = Caption(this,Guide,451,555,426,25,9,Palette.Gold);
        status.TextAlign = ContentAlignment.MiddleCenter;

        account = new Panel { Bounds = new Rectangle(438,140,451,428), Visible = false };
        Controls.Add(account);
        Caption(account,"macOS 内的 Apple 账号",13,10,415,40,16,Palette.Light,true);
        Caption(account,Login,13,58,429,44,10,Palette.Gold);
        Caption(account,"1    在受支持的 Mac 上，打开苹果菜单 → 系统设置。",13,116,435,46,10.5f,Palette.Light);
        Caption(account,"2    在边栏顶部选择「登录 Apple 账号」。",13,164,435,46,10.5f,Palette.Light);
        Caption(account,"3    仅在 Apple 系统界面输入账号、密码和验证码。",13,212,435,46,10.5f,Palette.Light);
        Caption(account,"在 Mac 终端进入工具目录，检查网络与时间偏差。\n/bin/bash AppleAccount.command --check\n将 --check 换成 --time 可打开日期与时间设置。",13,273,439,72,9.5f,Palette.Soft);
        ActionButton(account,"打开工具目录",13,372,251,50,Finish.Launch,delegate { Open(ExportTools()); });
        ActionButton(account,"返回",277,372,162,50,Finish.Outline,delegate { ShowAccount(false); });

        // These stay accessible on both pages, even while a script is running.
        ActionButton(this,"",810,36,34,34,Finish.Minimize,
            delegate { WindowState = FormWindowState.Minimized; }).AccessibleName = "最小化";
        ActionButton(this,"",846,36,34,34,Finish.Close,
            delegate { Close(); }).AccessibleName = "关闭启动器";
        timer.Interval = 500;
        timer.Tick += delegate { Poll(); };
        ResumeLayout(true);
    }

    public void ShowAccount(bool show)
    {
        foreach (Control c in Controls)
            if (c != account && c.Top >= account.Top) c.Visible = !show;
        account.Visible = show;
        if (show) { account.BringToFront(); account.SelectNextControl(null,true,true,true,true); }
        else mode.Focus();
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

    public ProcessStartInfo Prepare(string operation, string dir)
    {
        string flags;
#if GPU
        switch (operation) {
            case "Start": case "Compat":
                flags = " -Action " + operation + " -DisplayMode " + ProfileKeys[ModeIndex]; break;
            case "Manage": case "Check": case "Eject": flags = " -Action " + operation; break;
            default: throw new ArgumentException("未知操作");
        }
#else
        switch (operation) {
            case "Start": flags = ModeIndex == 1 ? " -Windowed" : ""; break;
            case "Check": flags = " -CheckOnly"; break;
            default: throw new ArgumentException("未知操作");
        }
#endif
        Extract(dir,Script);
        var ps = new ProcessStartInfo {
            FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),
                                    "WindowsPowerShell","v1.0","powershell.exe"),
            Arguments = "-NoLogo -NoProfile -ExecutionPolicy RemoteSigned -File \"" +
                        Path.Combine(dir,Script) + "\" -FromLauncher" + flags,
            WorkingDirectory = dir, UseShellExecute = false, CreateNoWindow = false
        };
        ps.EnvironmentVariables["MBA_PACKAGE_DIR"] = Application.StartupPath;
        return ps;
    }

    void Run(string operation)
    {
        if (child != null) return;
        jobDir = Path.Combine(Root,"Launcher",Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(jobDir);
        try {
            var info = Prepare(operation,jobDir);
            if (!File.Exists(info.FileName)) throw new IOException("找不到 Windows PowerShell 5.1。");
            child = Process.Start(info);
        }
        catch { CleanUp(); throw; }
        controls.Enabled = false;
        status.Text = "请查看 PowerShell 窗口。下载或安装时请勿强行关闭。";
        timer.Start();
    }

    void CleanUp()
    {
        try {
            File.Delete(Path.Combine(jobDir,Script));
            Directory.Delete(jobDir,false);
        }
        catch (UnauthorizedAccessException) { }
        catch (IOException) { }
    }

    void Poll()
    {
        if (!child.HasExited) return;
        timer.Stop();
        int code = child.ExitCode;
        child.Dispose();
        child = null;
        CleanUp();
        controls.Enabled = true;
        status.ForeColor = code == 0 ? Palette.Gold : Color.LightSalmon;
        status.Text = code == 0 ? "脚本已结束。请在虚拟机窗口中确认运行状态。" :
            "脚本退出码 " + code + "。请查看 PowerShell 报错，或运行环境检查。";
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
        timer.Dispose();
        if (child != null) child.Dispose(); // Never kill a running VM or interrupt its setup.
        base.OnFormClosed(e);
    }
}
