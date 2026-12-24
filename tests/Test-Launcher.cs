using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

class LauncherTest
{
    static void Check(bool result, string what)
    {
        if (!result) throw new Exception(what);
    }

    static void VerifyFile(string copy, string name)
    {
        Check(File.ReadAllBytes(copy).SequenceEqual(File.ReadAllBytes(name)), name);
    }

    static void Preview(Form view, string path)
    {
        Application.DoEvents();
        using (var bmp = new Bitmap(view.ClientSize.Width,view.ClientSize.Height)) {
            if (Environment.GetEnvironmentVariable("MBA_ISOLATED_XVFB") == "1") {
                // Under Mono, DrawToBitmap also paints invisible panels.
                using (var g = Graphics.FromImage(bmp)) {
                    g.CopyFromScreen(view.PointToScreen(Point.Empty),Point.Empty,bmp.Size);
                }
            } else view.DrawToBitmap(bmp,view.ClientRectangle);
            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    static void CheckSeal(Form view)
    {
        var seal = view.Controls.Cast<Control>().Single(c => c.GetType().Name == "Seal");
        Size original = seal.Size;
        try {
            foreach (int side in new [] { 70, 88, 105, 140, 280, 70 }) {
                seal.Size = new Size(side,side);
                using (var image = new Bitmap(side,side)) {
                    seal.DrawToBitmap(image,seal.ClientRectangle);
                    int mid = side/2, edge = (int)(side*.055);
                    Color blue = image.GetPixel(mid,mid);
                    Check(blue.B > blue.R + 80, "blue emblem at " + side);
                    Check(image.GetPixel(0,0).ToArgb() == view.BackColor.ToArgb(), "seal background");
                    int left=side, right=0, top=side, bottom=0;
                    for (int y=0; y<side; y++) {
                        for (int x=0; x<side; x++) {
                            var c = image.GetPixel(x,y);
                            if (c.B - c.R < 90) continue;
                            left = Math.Min(left,x);
                            right = Math.Max(right,x+1);
                            top = Math.Min(top,y);
                            bottom = Math.Max(bottom,y+1);
                        }
                    }
                    Check(Math.Abs(left + right - side) <= 1 && Math.Abs(top + bottom - side) <= 1,
                        "off-center emblem at " + side + " px: " + left + "," + (side-right) +
                        " / " + top + "," + (side-bottom));
                    foreach (int p in new [] { edge, side-1-edge }) {
                        foreach (Color gold in new [] { image.GetPixel(mid,p), image.GetPixel(p,mid) })
                            Check(gold.R > gold.B, "metal rim at " + side);
                    }
                }
            }
        } finally { seal.Size = original; }
    }

    static void WaitForWindowState(Form view, FormWindowState state)
    {
        var clock = Stopwatch.StartNew();
        do {
            Application.DoEvents();
            if (view.WindowState == state) return;
            System.Threading.Thread.Sleep(20);
        } while (clock.ElapsedMilliseconds < 2000);
        throw new Exception("Window state " + state + " requires a running window manager.");
    }

    static void CheckDisplay(Type type, Form view, string file)
    {
        var plan = type.GetMethod("DisplaySizes");
        Func<int,int,Size[]> sizes = (w,h) => (Size[])plan.Invoke(null,new object[] {w,h});
        Check(sizes(2560,1600).SequenceEqual(new [] {new Size(2560,1600),new Size(1920,1200),new Size(1600,1000)}),"16:10");
        Check(sizes(1920,1080).SequenceEqual(new [] {new Size(1920,1080),new Size(1600,900),new Size(1280,720)}),"16:9");
        Check(sizes(3840,2160)[1] == new Size(1920,1080),"4K");
        Check(sizes(1600,2560)[1] == new Size(1200,1920),"portrait");
        Check(sizes(1280,720).Length == 1,"small screen");
        foreach (Size s in new [] {new Size(3440,1440),new Size(2256,1504),new Size(1366,768)}) {
            int last = s.Width + 1;
            foreach (Size p in sizes(s.Width,s.Height)) {
                Check(p.Width < last && p.Height <= s.Height && p.Height >= 720 &&
                    Math.Abs((double)p.Width*s.Height/s.Width-p.Height) <= 1.0,"aspect or size");
                last = p.Width;
            }
        }
        var buttons = view.Controls.OfType<Panel>().SelectMany(p=>p.Controls.OfType<Button>());
        var open = buttons.Single(b=>b.Text.StartsWith("画质与流畅度"));
        open.PerformClick();
        var copy = buttons.Single(b=>b.Text=="复制终端命令");
        var pane = copy.Parent;
        var native = buttons.Single(b=>b.Text.StartsWith("清晰"));
        Check(copy.Visible && native.CanSelect && !open.Visible,"display page");
        Preview(view,file + ".display.png");
        if (Environment.GetEnvironmentVariable("MBA_ISOLATED_XVFB") == "1") {
            var bounds = Screen.FromControl(view).Bounds;
            var choices = sizes(bounds.Width,bounds.Height);
            var selected = choices[Math.Min(1,choices.Length-1)];
            copy.PerformClick();
            Check(Clipboard.GetText() == type.GetMethod("DisplayCommand").Invoke(null,
                new object[] {selected.Width,selected.Height}).ToString() +
                " && /usr/bin/open 'x-apple.systempreferences:com.apple.Accessibility-Settings.extension'","balanced command");
            pane.Controls.OfType<CheckBox>().Single().Checked = false;
            native.PerformClick();
            copy.PerformClick();
            Check(Clipboard.GetText() == type.GetMethod("DisplayCommand").Invoke(null,
                new object[] {bounds.Width,bounds.Height}).ToString(),"resolution only");
        }
        pane.Controls.OfType<Button>().Single(b=>b.Text.StartsWith("返回")).PerformClick();
        Check(open.Visible && !copy.Visible,"exit display page");
    }

    [STAThread]
    static void Main(string[] args)
    {
        string file = args[0];
        var assembly = Assembly.LoadFrom(file);
        Check(assembly.GetName().Version.Equals(new Version(2,1,0,0)), "launcher version");
        var type = assembly.GetType("Launcher",true);
        string fit = (string)type.GetMethod("DisplayCommand").Invoke(null,new object[] {2560,1600});
        Check(fit=="\"/Library/Application Support/VMware Tools/vmware-resolutionSet\" 2560 1600","native fit");
        string script = "Setup.ps1";
        string root = Path.Combine(Path.GetTempPath(),"蓝色 [test] " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try {
            using (var view = (Form)Activator.CreateInstance(type)) {
                CheckSeal(view);
                // Keep native hover colours out of before/after snapshots.
                if (Environment.GetEnvironmentVariable("MBA_ISOLATED_XVFB") == "1")
                    Cursor.Position = new Point(1,1);
                view.Show();
                Check(view.FormBorderStyle == FormBorderStyle.None && view.Size == view.ClientSize,
                      "no native title bar or frame");
                Check(view.ShowInTaskbar && !view.AutoScroll, "taskbar access and no system scrollbars");
                var buttons = view.Controls.OfType<Button>().ToArray();
                var minimize = buttons.Single(b => b.AccessibleName == "最小化");
                var close = buttons.Single(b => b.AccessibleName == "关闭启动器");
                Check(minimize.Right <= close.Left && view.ClientRectangle.Contains(close.Bounds)
                    && view.ClientRectangle.Contains(minimize.Bounds), "window buttons fit");
                Preview(view,file + ".png");
                CheckDisplay(type,view,file);
                var mode = type.GetProperty("ModeIndex");
                Check((int)mode.GetValue(view,null) == 0,"initial mode");
                type.GetMethod("ShowAccount").Invoke(view,new object[] { true });
                Check(close.CanSelect && minimize.CanSelect,"window controls on account page");
                Preview(view,file + ".account.png");
                type.GetMethod("ShowAccount").Invoke(view,new object[] { false });
                Preview(view,file + ".restored.png");
                if (Environment.GetEnvironmentVariable("MBA_ISOLATED_XVFB") == "1")
                    VerifyFile(file + ".png",file + ".restored.png");
                var picker = view.Controls.OfType<Panel>().SelectMany(p => p.Controls.OfType<Button>())
                    .Single(b => b.AccessibleName == "显示模式");
                Check(picker.Visible && picker.Enabled, "visible dropdown");
                picker.PerformClick();
                Application.DoEvents();
                var menu = (ContextMenuStrip)type.GetProperty("ModeMenu").GetValue(view,null);
                Check(menu != null && menu.Visible && menu.Items.Count == 2, "menu");
                menu.Items[1].PerformClick();
                Check((int)mode.GetValue(view,null) == 1, "selection");
                menu.Close();
                Application.DoEvents();
                string[] expected = new [] {""," -Windowed"};
                string[] actions = new [] {"Start","Check"};
                foreach (string action in actions) {
                    for (int i=0; i<expected.Length; i++) {
                        mode.SetValue(view,i,null);
                        var ps = (ProcessStartInfo)type.GetMethod("Prepare").Invoke(view,new object[] {action,root});
                        string path = Path.Combine(root,script);
                        string flags = (action == "Start" ? expected[i] : " -CheckOnly");
                        Check(ps.Arguments == "-NoLogo -NoProfile -ExecutionPolicy RemoteSigned -File \"" +
                            path + "\" -FromLauncher" + flags,"command " + ps.Arguments);
                        Check(!ps.UseShellExecute && !ps.CreateNoWindow && ps.WorkingDirectory == root, "console");
                        Check(ps.FileName.EndsWith("powershell.exe") && !String.IsNullOrEmpty(ps.EnvironmentVariables["MBA_PACKAGE_DIR"]), "PowerShell");
                        VerifyFile(path,script);
                        File.Delete(path);
                    }
                }
                var tools = (string)type.GetMethod("ExportTools").Invoke(null,null);
                Check(tools == (string)type.GetMethod("ExportTools").Invoke(null,null),"tool path");
                foreach (string name in new [] {"AppleAccount.command","Terminal.command","FrameTest.html","README.md","Standalone.md"})
                    VerifyFile(Path.Combine(tools,name),name);
                VerifyFile(Path.Combine(tools,"Smooth.command"),"Smooth.command");
                minimize.PerformClick();
                WaitForWindowState(view,FormWindowState.Minimized);
                view.WindowState = FormWindowState.Normal;
                WaitForWindowState(view,FormWindowState.Normal);
                Check(view.Visible && close.CanSelect, "restore window");
                close.PerformClick();
                Check(view.IsDisposed,"close button");
            }
        }
        finally { Directory.Delete(root,true); }
        Console.WriteLine("PASS  " + Path.GetFileName(file) + "  UI, embedded scripts, all options, tools");
    }
}
