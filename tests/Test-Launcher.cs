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

    [STAThread]
    static void Main(string[] args)
    {
        string file = args[0];
        bool gpu = file.EndsWith("-GPU.exe",StringComparison.Ordinal);
        var assembly = Assembly.LoadFrom(file);
        Check(assembly.GetName().Version.Equals(new Version(1,1,4,0)), "launcher version");
        var type = assembly.GetType("Launcher",true);
        string script = gpu ? "TryGPU.ps1" : "Setup.ps1";
        string root = Path.Combine(Path.GetTempPath(),"蓝色 [test] " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try {
            using (var view = (Form)Activator.CreateInstance(type)) {
                CheckSeal(view);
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
                var compat = view.Controls.OfType<Panel>().SelectMany(p => p.Controls.OfType<Button>())
                    .SingleOrDefault(b => b.Text == "兼容启动");
                Check(gpu ? compat != null && compat.Visible && compat.Enabled : compat == null, "GPU compat button");
                Check(picker.Visible && picker.Enabled, "visible dropdown");
                picker.PerformClick();
                Application.DoEvents();
                var menu = (ContextMenuStrip)type.GetProperty("ModeMenu").GetValue(view,null);
                Check(menu != null && menu.Visible && menu.Items.Count == (gpu ? 6 : 2), "menu");
                menu.Items[1].PerformClick();
                Check((int)mode.GetValue(view,null) == 1, "selection");
                menu.Close();
                Application.DoEvents();
                string[] expected = gpu ? new [] {"Keep","Native","Steady","High","Wide","Tall"} : new [] {""," -Windowed"};
                string[] actions = gpu ? new [] {"Start","Compat","Check","Manage","Eject"} : new [] {"Start","Check"};
                foreach (string action in actions) {
                    for (int i=0; i<expected.Length; i++) {
                        mode.SetValue(view,i,null);
                        var ps = (ProcessStartInfo)type.GetMethod("Prepare").Invoke(view,new object[] {action,root});
                        string path = Path.Combine(root,script);
                        string flags = gpu ? " -Action " + action + (action == "Start" || action == "Compat" ? " -DisplayMode " + expected[i] : "")
                                           : (action == "Start" ? expected[i] : " -CheckOnly");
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
                foreach (string name in new [] {"AppleAccount.command","Terminal.command","FrameTest.html","README.md","GPU.md"})
                    VerifyFile(Path.Combine(tools,name),name);
                if (!gpu) VerifyFile(Path.Combine(tools,"Smooth.command"),"Smooth.command");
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
