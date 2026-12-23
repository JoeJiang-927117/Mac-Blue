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
[assembly: AssemblyVersion("1.1.0.0")]

internal sealed class Launcher : Form
{
#if GPU
    const string Edition = "GPU";
    const string Script = "TryGPU.ps1";
    const string Subtitle = "GPU   /   macOS Tahoe 26.4+   ·   Beta";
    const string Guide = "首次使用请先关闭 VMware，检查 WHPX 和 Vulkan。";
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

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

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
        ClientSize = new Size(920,612);
        BackColor = Palette.Night;
        Font = new Font(Typeface,10);
        Text = "Mac Blue Apple   ·   " + Edition;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        AutoScroll = true;
        StartPosition = FormStartPosition.CenterScreen;
        if (Windows) Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        cover = new Cover {
            Bounds = new Rectangle(0,0,408,612), Art = Artwork("Nocturne.png"), TabStop = false
        };
        Controls.Add(cover);
        DoubleBuffered = true;
        Controls.Add(new Seal { Bounds = new Rectangle(451,34,70,70), Logo = Artwork("Blue.png") });
        Caption(this,"Mac Blue Apple",541,27,299,52,26,Palette.Light,false,Windows ? "Georgia" : "DejaVu Serif");
        Caption(this,Subtitle,546,77,298,26,10,Palette.Gold);
        Controls.Add(new Ornament { Bounds = new Rectangle(451,118,426,18) });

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
        ActionButton(controls,"管理虚拟机",72,181,130,32,Finish.Link,delegate { Run("Manage"); });
        ActionButton(controls,"弹出安装盘",224,181,130,32,Finish.Link,delegate { Run("Eject"); });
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
        Caption(account,"也可将工具目录里的 AppleAccount.command 复制到 Mac，\n在终端运行它打开系统设置。启动器不会接收登录信息。",13,273,440,72,9.5f,Palette.Soft);
        ActionButton(account,"打开工具目录",13,372,251,50,Finish.Launch,delegate { Open(ExportTools()); });
        ActionButton(account,"返回",277,372,162,50,Finish.Outline,delegate { ShowAccount(false); });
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
            case "Start": flags = " -Action Start -DisplayMode " + ProfileKeys[ModeIndex]; break;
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

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (Windows) {
            int dark = 1, color = ColorTranslator.ToWin32(Palette.Night);
            DwmSetWindowAttribute(Handle,20,ref dark,4);
            DwmSetWindowAttribute(Handle,35,ref color,4);
        }
        var area = Screen.FromControl(this).WorkingArea;
        if (Height > area.Height || Width > area.Width) {
            AutoScrollMinSize = ClientSize;
            Size = new Size(Math.Min(Width,area.Width),Math.Min(Height,area.Height));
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
