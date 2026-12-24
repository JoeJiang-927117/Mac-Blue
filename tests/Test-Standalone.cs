using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

class StandaloneTest
{
    const string Good = "ok   host: Windows on x86-64\nok   qemu: qemu-system-x86_64.exe\n" +
        "ok   vulkan: example\nok   reims-util: version\nok   desktop: available\n" +
        "ok   hypervisor platform: on, with a hypervisor running\n" +
        "FAIL qemu for vmapple-arm64 VMs: QEMU is not installed (omitted)\n" +
        "FAIL checkout: no install record: reims-ctl update needs scripts\\install.ps1 to have run\n";

    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    static void Reject(Action action, string text)
    {
        try { action(); }
        catch (IOException error) {
            Check(error.Message.Contains(text),error.Message);
            return;
        }
        throw new Exception("expected refusal: " + text);
    }

    static void Bundle(string root)
    {
        string ctl = RuntimeBundle.Prepare(root,Console.WriteLine);
        Check(ctl == RuntimeBundle.Prepare(root,Console.WriteLine),"not reusing the engine");
        var runner = new Controller(ctl,root,Console.WriteLine);
        var command = runner.Info(new []{"create","offline","--installer",Path.Combine(root,"test & [A].img")});
        Check(command.CreateNoWindow && !command.UseShellExecute && command.FileName == ctl,"no console");
        Check(command.Arguments.EndsWith("test & [A].img\""),"path quoting");
        Check(command.EnvironmentVariables["REIMS_CTL_DATA_DIR"] == Path.Combine(root,"data"),"data isolation");
        Check(command.EnvironmentVariables["REIMS_CTL_QEMU"] == null,"engine override");
        var boot = runner.BootInfo(Path.Combine(root,"opencore.qcow2"));
        Check(File.Exists(boot.FileName) && boot.Arguments.Contains("--no-ovmf") &&
              boot.Arguments.Contains("ReimsGraphics.kext") && boot.Arguments.Contains("zh-Hans:252"),"boot plan");
        Check(File.Exists(Path.Combine(boot.EnvironmentVariables["XDG_CACHE_HOME"],"reims-util","OpenCore-1.0.8-RELEASE.zip")),"boot files");
        File.AppendAllText(ctl,"invalid");
        Reject(delegate { RuntimeBundle.Prepare(root,delegate {}); },"校验失败");
    }

    static void Scenarios(string root)
    {
        var plan = new Plan { Width=2560,Height=1600,Hz=165,DiskGiB=85,FreeMiB=11264 };
        var calls = new List<string>();
        string state = null, diagnostic = Good, media = "disc";
        bool failCreate = false, failNetwork = false;
        Func<string[],Reply> exec = delegate(string[] args) {
            calls.Add(String.Join(" ",args));
            switch (args[0]) {
                case "doctor": return new Reply(1,diagnostic);
                case "gpus": return new Reply(0," 1. Intel  [8086:1111]\n 2. NVIDIA  [10de:1111]\n");
                case "list":
                    return new Reply(0,state == null ? "[]" :
                        "[{\"name\":\""+plan.Name+"\",\"state\":\""+state+"\",\"dir\":\"C:\\\\VMs\\\\中文\"}]");
                case "create":
                    if (failCreate) return new Reply(1,"");
                    state="stopped"; break;
                case "start": state="running"; break;
                case "show": return new Reply(0,"  installer     "+media+"\r\n");
                case "eject": media="none"; break;
                case "set": if (failNetwork) return new Reply(1,""); break;
                default: throw new Exception(calls.Last());
            }
            return new Reply(0,"");
        };
        var machine = new Machine(plan,exec,delegate {});
        Func<bool> yes=delegate{return true;};
        foreach (var d in new []{"FAIL hypervisor platform: off\n","FAIL vulkan: missing\n","FAIL cpu: AVX2\n"}) {
            diagnostic = Good + d;
            Reject(machine.Inspect,d.Contains("cpu") ? "cpu" : d.Contains("vulkan") ? "Vulkan" : "optionalfeatures");
        }
        diagnostic = Good.Replace("ok   qemu:","ignored:");
        Reject(machine.Inspect,"qemu");
        diagnostic = Good;
        machine.Inspect();
        Check(machine.Cards.Count==2,"adapter parsing");
        Check(plan.Display().Contains("16:10") && plan.Rate=="120","16:10 laptop");
        plan.Width=3840; plan.Height=2160;
        Check(plan.Rate=="60" && plan.Display().Contains("16:9"),"4K load");
        plan.Mode=DisplayMode.Native;
        Check(plan.Rate=="auto" && !plan.Display().Any(x=>x.Contains(":")),"native");
        plan.Mode=DisplayMode.High; plan.Hz=75;
        Check(plan.Rate=="75","refresh cap");
        plan.Mode=DisplayMode.Window;
        Check(plan.Display().Contains("1280x720") && plan.Display().Contains("false"),"low load");
        plan.Mode=DisplayMode.Steady; plan.GPU="2";
        machine.Start(delegate{return false;});
        Check(!calls.Any(x=>x.StartsWith("create ")),"creation denied");
        plan.DiskGiB=30;
        Reject(delegate { machine.Start(yes); },"磁盘空间不足");
        plan.DiskGiB=80;
        plan.FreeMiB=7000;
        Reject(delegate { machine.Start(yes); },"内存");
        plan.FreeMiB=12000;
        plan.Source=Media.Fixed264; failCreate=true;
        Reject(delegate { machine.Start(yes); },"26.4");
        Check(calls.Last().Contains("--macos 26.4 --offline --network false"),"pinned, no fallback");
        plan.Source=Media.Offline;
        plan.Image = Path.Combine(root,"可信 [2].img");
        Check(plan.Create().Contains(plan.Image) && !plan.Create().Contains("--macos"),"local image");
        plan.Source=Media.Recovery;
        Check(plan.Create().Contains("--installer") && plan.Create().Contains("true"),"recovery");
        plan.Source=Media.Tahoe; failCreate=false;
        machine.Start(yes);
        Check(calls.Any(x=>x.StartsWith("create tahoe --macos tahoe --network true") &&
            x.Contains("--graphics reims-vgpu") && x.Contains("--gpu 2") && x.Contains("--ssh-port 0")),"ordinary first boot");
        Check(machine.Current.State=="running","launch");
        int created=calls.Count(x=>x.StartsWith("create "));
        machine.Start(yes);
        Check(calls.Count(x=>x.StartsWith("start "))==1,"duplicate boot");
        Reject(delegate { machine.Finish(yes); },"正常关机");
        foreach (string s in new []{"paused","broken","unknown"}) {
            state=s;
            Reject(delegate { machine.Start(yes); },s=="paused"?"暂停":"状态");
        }
        state="stopped"; failNetwork=true;
        Reject(delegate { machine.Finish(yes); },"网络设置");
        failNetwork=false;
        machine.Finish(yes);
        Check(calls.Count(x=>x.StartsWith("eject "))==1,"retry without ejecting twice");
        machine.Start(yes);
        Check(created==calls.Count(x=>x.StartsWith("create ")) && calls.Any(x=>x.StartsWith("set tahoe --borderless")),"reuse");
        Console.WriteLine("PASS  Four sources, GPU and screen profiles, state transitions, network recovery");
    }

    [STAThread]
    static void Main(string[] args)
    {
        string root=Path.Combine(Path.GetTempPath(),"Mac 测试 [" + Guid.NewGuid().ToString("N")+"]");
        Directory.CreateDirectory(root);
        try {
            Scenarios(root);
            Bundle(root);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var form = new Launcher()) {
                form.Show();
                Application.DoEvents();
                using (var b=new Bitmap(form.Width,form.Height)) {
                    if (Environment.GetEnvironmentVariable("MBA_ISOLATED_XVFB")=="1") {
                        using (var g=Graphics.FromImage(b))
                            g.CopyFromScreen(form.PointToScreen(Point.Empty),Point.Empty,b.Size);
                    } else form.DrawToBitmap(b,form.ClientRectangle);
                    b.Save(args[0]+".png",System.Drawing.Imaging.ImageFormat.Png);
                }
                var buttons=form.Controls.OfType<Panel>().SelectMany(p=>p.Controls.OfType<Button>()).ToArray();
                Check(buttons.Count(b=>b.Visible && b.AccessibleName!=null)==3,"pickers");
                buttons.Single(b=>b.Text=="运行记录").PerformClick(); Application.DoEvents();
                Check(buttons.Single(b=>b.Text=="返回").Visible,"run log");
                buttons.Single(b=>b.Text=="返回").PerformClick(); Application.DoEvents();
                Check(buttons.Single(b=>b.Text=="启动 macOS").Visible,"dashboard");
                form.Controls.OfType<Button>().Single(b=>b.AccessibleName=="关闭启动器").PerformClick();
                Check(form.IsDisposed,"close");
            }
        } finally { Directory.Delete(root,true); }
        Console.WriteLine("PASS  Offline bundle, integrity checks, native UI and tools");
    }
}
