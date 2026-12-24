using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed partial class Launcher
{
    const string Edition = "Standalone";
    const string Subtitle = "TAHOE    /    Vulkan   ·   Windows x64";
    static readonly string[] Files = { "Terminal.command", "AppleAccount.command", "FrameTest.html", "Standalone.md" };
    static string Home { get { return Path.Combine(Root,Edition); } }
    static readonly string[] Sources = {
        "Tahoe   ·   当前版   /   Apple 在线恢复", "Tahoe 26.4   ·   指定版本   /   Apple 目录",
        "本地恢复盘   ·   IMG 或 DMG", "本地完整离线盘   ·   IMG"
    };
    static readonly string[] Displays = {
        "智能全屏   ·   60 / 120 Hz 上限", "原生全屏   ·   跟随显示器", "高刷全屏   ·   120 Hz 上限",
        "标准全屏   ·   60 Hz", "轻量窗口   ·   720p / 800p   ·   60 Hz"
    };
    readonly List<string> adapters = new List<string>{"自动选择   ·   优先独立显卡"};
    readonly List<string> adapterKeys = new List<string>{"auto"};
    readonly List<string> lines = new List<string>();
    readonly object gate = new object();
    readonly Timer refresh = new Timer();
    int source, display, card;
    Panel page, logPage;
    Label summary, footer;
    TextBox history;
    EngravedButton system, graphics, screen;
    bool busy, changed;
    string lastLine;

    [StructLayout(LayoutKind.Sequential)]
    struct Memory {
        public uint Length, Load;
        public ulong Total, Available, TotalPage, FreePage, TotalVirtual, FreeVirtual, Extended;
    }
    [DllImport("kernel32.dll")]
    static extern bool GlobalMemoryStatusEx(ref Memory memory);
    [DllImport("user32.dll")]
    static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("user32.dll")]
    static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
    [DllImport("gdi32.dll")]
    static extern int GetDeviceCaps(IntPtr dc, int index);

    static Plan Host()
    {
        var p = new Plan();
        var bounds = Screen.PrimaryScreen.Bounds;
        p.Width = bounds.Width;
        p.Height = bounds.Height;
        if (!Windows) return p;
        var m = new Memory { Length = (uint)Marshal.SizeOf(typeof(Memory)) };
        if (!GlobalMemoryStatusEx(ref m)) throw new IOException("无法读取可用内存。");
        p.FreeMiB = (long)(m.Available >> 20);
        p.DiskGiB = new DriveInfo(Path.GetPathRoot(Home)).AvailableFreeSpace >> 30;
        IntPtr dc = GetDC(IntPtr.Zero);
        if (dc != IntPtr.Zero) {
            try { p.Hz = GetDeviceCaps(dc,116); } // VREFRESH
            finally { ReleaseDC(IntPtr.Zero,dc); }
        }
        return p;
    }

    void Pick(EngravedButton anchor, IList<string> values, int active, Action<int> set)
    {
        var menu = new ContextMenuStrip {
            ShowImageMargin = false, Font = anchor.Font, BackColor = Palette.Surface, Renderer = new NightMenu()
        };
        for (int i=0; i<values.Count; i++) {
            int index = i;
            var item = new ToolStripMenuItem((i == active ? "  ✓   " : "       ") + values[i]) {
                ForeColor = i == active ? Palette.Gold : Palette.Light,
                AutoSize = false, Size = new Size(anchor.Width-3,anchor.Height)
            };
            item.Click += delegate { set(index); anchor.Focus(); };
            menu.Items.Add(item);
        }
        menu.Closed += delegate { if (IsHandleCreated) BeginInvoke((MethodInvoker)delegate { menu.Dispose(); }); };
        menu.Show(anchor,new Point(0,anchor.Height));
    }

    void BuildControls()
    {
        var pref = Path.Combine(Home,"selection.txt");
        if (File.Exists(pref)) {
            try {
                var rows = File.ReadAllLines(pref);
                int index;
                if (rows.Length == 2 && Int32.TryParse(rows[0],out index) && index >= 0 && index < Sources.Length)
                    source = index;
                if (rows.Length == 2 && Int32.TryParse(rows[1],out index) && index >= 0 && index < Displays.Length)
                    display = index;
            } catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        page = new Panel { Bounds = new Rectangle(451,145,426,435) };
        Controls.Add(page);
        Caption(page,"系统与安装源",0,0,180,27,11,Palette.Light,true);
        Caption(page,"4 vCPU    /    8 GiB    /    128 GiB",170,0,256,27,9,Palette.Soft).TextAlign = ContentAlignment.MiddleRight;
        system = ActionButton(page,Sources[source],0,32,426,41,Finish.Picker,delegate {
            Pick(system,Sources,source,delegate(int i) {
                source = i;
                system.Text = Sources[i];
                Status("每个来源单独建盘，已有系统将直接启动。",false);
            });
        });
        system.AccessibleName = "系统与安装源";
        Caption(page,"画质与刷新率",0,86,163,27,11,Palette.Light,true);
        var monitor = Host();
        var size = monitor.Width + " × " + monitor.Height;
        if (monitor.Hz > 1) size += "    /    " + monitor.Hz + " Hz";
        Caption(page,"主屏幕    " + size,157,86,269,27,9,Palette.Soft).TextAlign = ContentAlignment.MiddleRight;
        screen = ActionButton(page,Displays[display],0,118,426,41,Finish.Picker,delegate {
            Pick(screen,Displays,display,delegate(int i) { display = i; screen.Text = Displays[i]; });
        });
        screen.AccessibleName = "显示模式";
        Caption(page,"图形设备",0,172,154,27,11,Palette.Light,true);
        Caption(page,"环境检查后可指定显卡",150,172,276,27,9,Palette.Soft).TextAlign = ContentAlignment.MiddleRight;
        graphics = ActionButton(page,adapters[0],0,204,426,41,Finish.Picker,delegate {
            if (adapters.Count == 1) { RunJob("check"); return; }
            Pick(graphics,adapters,card,delegate(int i) { card = i; graphics.Text = adapters[i]; });
        });
        graphics.AccessibleName = "图形设备";
        ActionButton(page,"启动 macOS",0,268,252,48,Finish.Launch,delegate { RunJob("start"); });
        ActionButton(page,"环境检查",264,268,162,48,Finish.Outline,delegate { RunJob("check"); });
        ActionButton(page,"完成安装",0,328,97,32,Finish.Link,delegate { RunJob("finish"); });
        ActionButton(page,"运行记录",110,328,97,32,Finish.Link,delegate { SystemLog(true); });
        ActionButton(page,"安装指南",220,328,97,32,Finish.Link,delegate { Guide(); });
        ActionButton(page,"开发工具",329,328,97,32,Finish.Link,delegate { Open(ExportTools()); });
        page.Controls.Add(new Ornament { Bounds = new Rectangle(0,365,426,16) });
        summary = Caption(page,"首次启动会创建独立虚拟机，按 Ctrl + Alt + Win 释放键盘。",0,384,426,46,9.5f,Palette.Gold);
        summary.TextAlign = ContentAlignment.MiddleCenter;

        logPage = new Panel { Bounds = page.Bounds, Visible = false };
        Controls.Add(logPage);
        Caption(logPage,"运行记录",0,0,180,32,13,Palette.Light,true);
        ActionButton(logPage,"打开日志目录",286,0,140,32,Finish.Link,delegate {
            Directory.CreateDirectory(Home);
            Open(Home);
        });
        history = new TextBox {
            Multiline = true, ReadOnly = true, WordWrap = true, BackColor = Palette.Surface,
            ForeColor = Palette.Light, BorderStyle = BorderStyle.None, ScrollBars = ScrollBars.Vertical,
            Bounds = new Rectangle(0,44,426,270), Font = new Font(Typeface,9.5f)
        };
        logPage.Controls.Add(history);
        footer = Caption(logPage,"尚无记录。",0,318,426,60,9,Palette.Gold);
        ActionButton(logPage,"安装指南",0,388,202,42,Finish.Outline,delegate { Guide(); });
        ActionButton(logPage,"返回",222,388,204,42,Finish.Outline,delegate { SystemLog(false); });
        refresh.Interval = 300;
        refresh.Tick += delegate { UpdateLog(); };
    }

    void Guide()
    {
        string text = "仅在符合 Apple 软件许可的 Apple 品牌硬件上虚拟化 macOS。\r\n\r\n" +
            "1. 关闭其他虚拟机。新建时在恢复界面打开磁盘工具，显示所有设备。仅初始化新建的空白 QEMU NVMe 或 HARDDISK（约 137 GB），选择 GUID 分区图和 APFS，命名 Macintosh HD。不确定目标请停止。\r\n\r\n" +
            "2. 在线恢复请选择「重新安装 macOS Tahoe」。26.4 离线盘请在恢复环境「实用工具 → 终端」运行\r\nsh /Volumes/Installer/install-macos.sh\r\n自行制作的 createinstallmedia 整盘镜像请选择本地安装。\r\n\r\n" +
            "3. 进入桌面后正常关机，再点「完成安装」弹盘并启用网络。以后选用相同来源启动。详细说明在「开发工具」内。";
        MessageBox.Show(this,text,"安装指南",MessageBoxButtons.OK,MessageBoxIcon.Information);
    }

    void SystemLog(bool show)
    {
        page.Visible = !show;
        logPage.Visible = show;
        if (show) { logPage.BringToFront(); UpdateLog(); }
    }

    void Status(string msg, bool warning)
    {
        footer.ForeColor = summary.ForeColor = warning ? Color.LightSalmon : Palette.Gold;
        footer.Text = summary.Text = msg;
    }

    void Log(string detail)
    {
        if (String.IsNullOrWhiteSpace(detail) || Machine.Optional(detail)) return;
        lock (gate) {
            lastLine = detail.Length > 480 ? detail.Substring(0,480) : detail;
            lines.Add(DateTime.Now.ToString("HH:mm:ss") + "   " + lastLine);
            if (lines.Count > 160) lines.RemoveRange(0,40);
            changed = true;
        }
    }

    void UpdateLog()
    {
        string body, last;
        lock (gate) {
            if (!changed) return;
            body = String.Join("\r\n",lines.ToArray());
            last = lastLine;
            changed = false;
        }
        history.Text = body;
        history.SelectionStart = body.Length;
        history.ScrollToCaret();
        if (busy) Status(last.Length > 80 ? last.Substring(0,78)+"…" : last,false);
        try { File.WriteAllText(Path.Combine(Home,"last.log"),body); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    bool Ask(Plan plan, bool finish)
    {
        if (finish) return MessageBox.Show(this,Sources[source] +
            "\r\n已进入过桌面，并从 macOS 正常关机？确认后将弹出安装盘并启用 NAT 网络。",
            "完成安装",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        if (plan.Local) {
            using (var dlg = new OpenFileDialog { CheckFileExists=true, Multiselect=false,
                Filter=plan.Offline ? "完整离线盘|*.img" : "恢复镜像|*.img;*.dmg" }) {
                if (dlg.ShowDialog(this) != DialogResult.OK) return false;
                plan.Image = dlg.FileName;
                if (plan.Offline && new FileInfo(plan.Image).Length < 12L*1024*1024*1024) {
                    MessageBox.Show(this,"离线安装盘过小，请检查是否选中了完整的原始整盘镜像。");
                    return false;
                }
            }
        }
        string sourceNote = plan.Local ? "仅使用可信的原版 Tahoe 26.4 或更高版本镜像，弹盘前请保留原文件。\r\n" + plan.Image :
            plan.Offline ? "指定 26.4，需下载约 18 GB。此版本可能已下架，且缺少后续安全更新。" :
            "从 Apple 下载约 1 GB 的恢复环境，再联网安装当前 Tahoe。具体版本由 Apple 提供，不固定 26.4。";
        return MessageBox.Show(this,sourceNote + "\r\n\r\n请确认符合 Apple 许可（仅限符合许可的 Apple 品牌硬件），已关闭其他虚拟机。图形驱动仍为 Beta。首次安装请先看安装指南。\r\n\r\n" +
            "当前可用 " + plan.DiskGiB + " GiB，建议至少 80 GiB。创建独立虚拟机 " + plan.Name + " 并启动？",
            "确认新建 · " + Sources[source],MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }

    void RunJob(string action)
    {
        if (busy) return;
        Plan plan = Host();
        plan.Source = (Media)source;
        plan.Mode = (DisplayMode)display;
        plan.GPU = adapterKeys[card];
        string expected = adapters[card];
        Directory.CreateDirectory(Home);
        busy = true;
        page.Enabled = false;
        SystemLog(true);
        Log("Mac Blue Apple  ·  " + Sources[source]);
        refresh.Start();
        var task = new BackgroundWorker();
        Machine machine = null;
        task.DoWork += delegate(object s,DoWorkEventArgs e) {
            var ctl = new Controller(RuntimeBundle.Prepare(Home,Log),Home,Log);
            machine = new Machine(plan,ctl.Run,Log);
            Func<bool> confirm = delegate { return (bool)Invoke(new Func<bool>(delegate { return Ask(plan,action == "finish"); })); };
            if (action == "finish") { e.Result = machine.Finish(confirm); return; }
            machine.Inspect();
            if (action == "check") {
                e.Result = "主机检测通过，已识别 " + machine.Cards.Count + " 张 Vulkan 显卡。返回后可选择。";
                return;
            }
            if (plan.GPU != "auto" && (!machine.Cards.ContainsKey(plan.GPU) || expected != machine.Cards[plan.GPU]))
                throw new IOException("显卡列表有变化，请重新选择。");
            File.WriteAllLines(Path.Combine(Home,"selection.txt"),new [] {source.ToString(),display.ToString()});
            e.Result = machine.Start(confirm);
        };
        task.RunWorkerCompleted += delegate(object s,RunWorkerCompletedEventArgs e) {
            busy = false;
            page.Enabled = true;
            refresh.Stop();
            if (machine != null && machine.Cards.Count > 0) {
                adapters.RemoveRange(1,adapters.Count-1);
                adapterKeys.RemoveRange(1,adapterKeys.Count-1);
                foreach (var pair in machine.Cards) { adapterKeys.Add(pair.Key); adapters.Add(pair.Value); }
                card = Math.Max(0,adapters.IndexOf(expected));
                graphics.Text = adapters[card];
            }
            string message = e.Error != null ? e.Error.Message : (string)e.Result;
            Log(message);
            UpdateLog();
            Status(message.Length > 80 ? "请查看上面的运行记录。" : message,e.Error != null);
            task.Dispose();
        };
        task.RunWorkerAsync();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (busy && e.CloseReason == CloseReason.UserClosing) {
            e.Cancel = true;
            SystemLog(true);
            Status("正在执行任务，请先最小化，完成后再关闭。",true);
        }
        base.OnFormClosing(e);
    }

    void DisposeControls() { refresh.Dispose(); }
}
