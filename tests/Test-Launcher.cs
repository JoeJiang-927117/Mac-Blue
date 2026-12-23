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

    [STAThread]
    static void Main(string[] args)
    {
        string file = args[0];
        bool gpu = file.EndsWith("-GPU.exe",StringComparison.Ordinal);
        var assembly = Assembly.LoadFrom(file);
        var type = assembly.GetType("Launcher",true);
        string script = gpu ? "TryGPU.ps1" : "Setup.ps1";
        string root = Path.Combine(Path.GetTempPath(),"蓝色 [test] " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try {
            using (var view = (Form)Activator.CreateInstance(type)) {
                view.Show();
                Preview(view,file + ".png");
                var mode = type.GetProperty("ModeIndex");
                Check((int)mode.GetValue(view,null) == 0,"initial mode");
                type.GetMethod("ShowAccount").Invoke(view,new object[] { true });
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
                Check(menu != null && menu.Visible && menu.Items.Count == (gpu ? 6 : 2), "menu");
                menu.Items[1].PerformClick();
                Check((int)mode.GetValue(view,null) == 1, "selection");
                menu.Close();
                Application.DoEvents();
                string[] expected = gpu ? new [] {"Keep","Native","Steady","High","Wide","Tall"} : new [] {""," -Windowed"};
                string[] actions = gpu ? new [] {"Start","Check","Manage","Eject"} : new [] {"Start","Check"};
                foreach (string action in actions) {
                    for (int i=0; i<expected.Length; i++) {
                        mode.SetValue(view,i,null);
                        var ps = (ProcessStartInfo)type.GetMethod("Prepare").Invoke(view,new object[] {action,root});
                        string path = Path.Combine(root,script);
                        string flags = gpu ? " -Action " + action + (action == "Start" ? " -DisplayMode " + expected[i] : "")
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
                view.Close();
            }
        }
        finally { Directory.Delete(root,true); }
        Console.WriteLine("PASS  " + Path.GetFileName(file) + "  UI, embedded scripts, all options, tools");
    }
}
