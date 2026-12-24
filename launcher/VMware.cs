using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

internal sealed partial class Launcher
{
    const string Edition = "VMware";
    const string Script = "Setup.ps1";
    const string Subtitle = "VMWARE   /   macOS Sequoia 15";
    const string Guide = "请先确认 Apple 许可，启动时留意 PowerShell 窗口。";
    const string Shortcut = "切换全屏     Ctrl + Alt + Enter";
    const string Note = "安装 VMware Tools 后可自动适应屏幕分辨率。";
    const string Login = "OC4VM 不支持系统登录，请在 Mac 上创建本地用户。";
    static readonly string[] Modes = { "全屏启动", "普通窗口" };
    static readonly string[] Files = { "AppleAccount.command", "Terminal.command", "Smooth.command", "FrameTest.html", "README.md", "Standalone.md" };
    EngravedButton mode;
    public ContextMenuStrip ModeMenu { get; private set; }
    Panel account;
    int selected;
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    Panel controls;
    Label status;
    Process child;
    string jobDir;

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

    public void ShowAccount(bool show)
    {
        foreach (Control c in Controls)
            if (c != account && c.Top >= account.Top) c.Visible = !show;
        account.Visible = show;
        if (show) { account.BringToFront(); account.SelectNextControl(null,true,true,true,true); }
        else mode.Focus();
    }
    public ProcessStartInfo Prepare(string operation, string dir)
    {
        string flags;
        switch (operation) {
            case "Start": flags = ModeIndex == 1 ? " -Windowed" : ""; break;
            case "Check": flags = " -CheckOnly"; break;
            default: throw new ArgumentException("未知操作");
        }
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

    public static string DisplayCommand(int width, int height)
    {
        if (width < 1 || height < 1) throw new ArgumentOutOfRangeException();
        return "\"/Library/Application Support/VMware Tools/vmware-resolutionSet\" " +
            width.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " +
            height.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    void FitScreen()
    {
        var bounds = Screen.FromControl(this).Bounds;
        string command = DisplayCommand(bounds.Width,bounds.Height);
        string description = "此屏幕为 " + bounds.Width + " × " + bounds.Height +
            "。请把启动器拖到虚拟机所在的显示器再使用。\r\n\r\n" +
            "先收起全屏工具栏，试用「查看 → 立即适应客户机」。若仍有黑边，关闭自动适应客户机，在已安装 VMware Tools 的 Mac 终端运行以下命令。\r\n\r\n" +
            command + "\r\n\r\n要复制这条命令到 Windows 剪贴板吗？不会自动运行。";
        if (MessageBox.Show(this,description,"贴合屏幕",MessageBoxButtons.YesNo,
                MessageBoxIcon.Information) == DialogResult.Yes) {
            Clipboard.SetText(command);
            status.Text = "已复制。请在 Mac 终端中粘贴执行。";
        }
    }

    void BuildControls()
    {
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
        ActionButton(controls,"贴合屏幕",35,181,140,32,Finish.Link,delegate { FitScreen(); });
        ActionButton(controls,"Workstation  安装指引   ↗",179,181,220,32,Finish.Link,
            delegate { Open("https://knowledge.broadcom.com/external/article/368667/"); });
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

        timer.Interval = 500;
        timer.Tick += delegate { Poll(); };
    }

    void DisposeControls()
    {
        timer.Dispose();
        if (child != null) child.Dispose();
    }
}
