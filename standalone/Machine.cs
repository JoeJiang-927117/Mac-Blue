using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;

internal enum Media { Tahoe, Fixed264, Recovery, Offline }
internal enum DisplayMode { Smart, Native, High, Steady, Window }

internal sealed class Plan
{
    public Media Source;
    public DisplayMode Mode;
    public string GPU = "auto", Image;
    public int Width, Height, Hz;
    public long DiskGiB, FreeMiB;
    public string Name { get { return new [] {"tahoe","tahoe-264","recovery","offline"}[(int)Source]; } }
    public bool Offline { get { return Source == Media.Fixed264 || Source == Media.Offline; } }
    public bool Local { get { return Source == Media.Recovery || Source == Media.Offline; } }

    public string Rate {
        get {
            if (Mode == DisplayMode.Native) return "auto";
            bool fast = Mode == DisplayMode.High || (Mode == DisplayMode.Smart &&
                Hz > 60 && (long)Width * Height <= 4096000 && FreeMiB >= 10240);
            int ceiling = fast ? 120 : 60;
            return (Hz > 1 ? Math.Min(ceiling,Hz) : ceiling).ToString();
        }
    }

    // A shape avoids fractional resampling on common displays. For unusual
    // shapes let the borderless display follow the screen without a ratio lock.
    public string[] Display()
    {
        bool window = Mode == DisplayMode.Window;
        double shape = Width/(double)Math.Max(1,Height);
        string size = window ? (shape < 1.7 ? "1280x800" : "1280x720") :
            Math.Abs(shape - 1.6) < .005 ? "16:10" :
            Math.Abs(shape - 16.0/9) < .005 ? "16:9" : "1600x900";
        // A numeric size clears a previous ratio lock. Without a ratio lock
        // the borderless surface follows the actual monitor, including DPI.
        if (Mode == DisplayMode.Native && Width > 0 && Height > 0)
            size = Width.ToString() + "x" + Height.ToString();
        return new [] {"--borderless",window ? "false" : "true","--resolution",size,
                       "--refresh-rate",Rate,"--gpu",GPU};
    }

    public string[] Create()
    {
        var args = new List<string> {"create",Name};
        if (Local) {
            if (String.IsNullOrWhiteSpace(Image) || !Path.IsPathRooted(Image) ||
                !Regex.IsMatch(Image, Offline ? @"\.img$" : @"\.(img|dmg)$", RegexOptions.IgnoreCase))
                throw new IOException("请先选择可信的完整安装介质。");
            args.AddRange(new [] {"--installer",Image});
        } else if (Offline) args.AddRange(new [] {"--macos","26.4","--offline"});
        else args.AddRange(new [] {"--macos","tahoe"});
        args.AddRange(new [] {"--network", Offline ? "false" : "true","--graphics","reims-vgpu",
            "--cpus","4","--memory","8G","--disk-size","128G","--ssh-port","0"});
        args.AddRange(Display());
        return args.ToArray();
    }
}

[DataContract]
internal sealed class Guest
{
    [DataMember(Name="name",IsRequired=true)] public string Name;
    [DataMember(Name="state",IsRequired=true)] public string State;
    [DataMember(Name="dir",IsRequired=true)] public string Directory;
}

internal sealed class Machine
{
    readonly Func<string[],Reply> execute;
    readonly Action<string> log;
    public readonly Plan Plan;
    public readonly Dictionary<string,string> Cards = new Dictionary<string,string>();
    public Guest Current;
    public Machine(Plan plan, Func<string[],Reply> run, Action<string> output)
    {
        Plan = plan;
        execute = run;
        log = output;
    }

    string Require(string error, params string[] args)
    {
        Reply r = execute(args);
        if (r.Code != 0) throw new IOException(error+"（退出码 "+r.Code+"）");
        return r.Output;
    }

    public static bool Optional(string line)
    {
        return line.StartsWith("FAIL checkout: no install record: reims-ctl update needs ",StringComparison.Ordinal)
            || line.StartsWith("FAIL qemu for vmapple-arm64 VMs: QEMU is not installed (",StringComparison.Ordinal);
    }

    static void CheckDoctor(Reply result)
    {
        var lines = result.Output.Split(new [] {'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
        var faults = new List<string>();
        foreach (string line in lines.Where(x => x.StartsWith("FAIL ") && !Optional(x))) {
            if (line.StartsWith("FAIL hypervisor platform:"))
                faults.Add("请在 Windows 按 Win + R，运行 optionalfeatures，启用「Windows 虚拟机监控程序平台」，确认 BIOS 虚拟化已开启并重启。");
            else if (line.StartsWith("FAIL vulkan:"))
                faults.Add("没有检测到 Vulkan 显卡，请更新显卡厂商驱动。");
            else faults.Add(line);
        }
        if (faults.Count != 0) throw new IOException(String.Join("\r\n",faults.ToArray()));
        if (result.Code != 0 && !(result.Code == 1 && lines.Any(Optional)))
            throw new IOException("主机检测异常退出，代码 " + result.Code);
        foreach (string key in new [] {"host","qemu","vulkan","hypervisor platform","reims-util","desktop"}) {
            if (!lines.Any(s => Regex.IsMatch(s,"^ok\\s+" + key + ":\\s+")))
                throw new IOException("主机检测没有返回 " + key + " 的结果。");
        }
        if (!Regex.IsMatch(result.Output,@"(?m)^ok\s+hypervisor platform: on, with a hypervisor running"))
            throw new IOException("Windows 虚拟机监控程序平台尚未就绪。");
    }

    Guest[] List()
    {
        string json = Require("读取虚拟机列表失败","list","--json").Trim();
        if (!json.StartsWith("[") || !json.EndsWith("]")) throw new IOException("无法识别虚拟机列表，已停止。");
        var decoder = new DataContractJsonSerializer(typeof(Guest[]));
        using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            return (Guest[])decoder.ReadObject(stream);
    }

    public void Inspect()
    {
        log("检查 Windows 虚拟化、Vulkan 和显示设备…");
        CheckDoctor(execute(new [] {"doctor"}));
        var cards = Require("读取显卡失败","gpus");
        Cards.Clear();
        foreach (Match m in Regex.Matches(cards,@"(?m)^\s*(\d+)\. (.+?)  \[([a-fA-F0-9]{4}:[a-fA-F0-9]{4})\]"))
            Cards.Add(m.Groups[1].Value, m.Groups[2].Value + " [" + m.Groups[3].Value + "]");
        var all = List();
        Current = all.SingleOrDefault(x => x.Name == Plan.Name);
        log("磁盘可用 " + Plan.DiskGiB + " GiB，内存可用 " + Plan.FreeMiB + " MiB。");
        log(Current == null ? "尚未创建此虚拟机。" : "当前状态 " + Current.State);
    }

    // Caller obtains explicit consent before creation, disk initialization in
    // Recovery and ejection. Never delete a VM or re-create an unknown state.
    public string Start(Func<bool> consent)
    {
        var all = List();
        var now = all.SingleOrDefault(x => x.Name == Plan.Name);
        if ((now == null) != (Current == null))
            throw new IOException("虚拟机列表有变化，请重新检查。");
        if (now != null && now.State == "running") return "虚拟机正在运行，请切换到已有窗口。";
        if (all.Any(v => v.State == "running" || v.State == "paused"))
            throw new IOException("有虚拟机正在运行或暂停，请先检查状态并正常关机。");
        if (now != null && (now.State != "stopped" || now.Directory != Current.Directory ||
                            String.IsNullOrWhiteSpace(now.Directory)))
            throw new IOException("虚拟机状态异常，未改动磁盘。请查看诊断记录。");
        if (Plan.DiskGiB < (now == null ? 60 : 5)) throw new IOException("磁盘空间不足。新装建议至少预留 80 GiB。");
        if (Plan.FreeMiB < 8192) throw new IOException("可用内存不足 8 GiB，请先关闭其他虚拟机和大型应用。");
        if (Plan.GPU != "auto" && !Cards.ContainsKey(Plan.GPU)) throw new IOException("选定的显卡已不可用，请重新检测。");
        log("显示模式 " + String.Join(" ",Plan.Display()));
        if (now == null) {
            if (!consent()) return "已取消创建。";
            log(Plan.Local ? "读取选定的安装镜像…" : "将从 Apple 获取安装介质，请保留此窗口。");
            string help = Plan.Source == Media.Fixed264 ?
                "无法创建 26.4。若 Apple 不再提供，请手动选择「当前版」或可信的本地离线盘。" :
                Plan.Local ? "本地镜像创建失败，请核对镜像格式、来源和剩余空间。" :
                "在线恢复创建失败。请检查 Apple 网络连接，或选择本地恢复镜像。";
            Require(help,Plan.Create());
            now = List().SingleOrDefault(x => x.Name == Plan.Name);
            if (now == null || now.State != "stopped") throw new IOException("创建后未检测到可启动的虚拟机，请先检查。");
            log("已创建独立虚拟机。首次进入桌面并关机后，请选「完成安装」。");
        } else {
            var args = new List<string>{"set",Plan.Name};
            args.AddRange(Plan.Display());
            Require("应用显示设置失败",args.ToArray());
        }
        Current = now;
        log("正在启动虚拟机。按 Ctrl + Alt + Win 释放键盘。");
        string output = Require("开机失败，请检查显卡驱动和虚拟化平台","start",Plan.Name);
        Current = List().SingleOrDefault(x => x.Name == Plan.Name);
        if (Current == null || Current.State != "running")
            throw new IOException("虚拟机进程未保持运行，请查看运行记录和 qemu.log。");
        if (output.Contains("no window") || output.Contains("headless") || output.Contains("not shown"))
            return "进程已启动，尚未确认画面。请查看运行记录。";
        return "已启动，按 Ctrl + Alt + Win 释放键盘。";
    }

    public string Finish(Func<bool> confirm)
    {
        var vm = List().SingleOrDefault(x => x.Name == Plan.Name);
        if (vm == null || vm.State != "stopped")
            throw new IOException("请先确认选择了正确的虚拟机，并在 macOS 内正常关机。");
        if (!confirm()) return "已取消弹盘。";
        string details = Require("检查安装介质失败","show",Plan.Name);
        if (!Regex.IsMatch(details,@"(?m)^\s+installer\s+none\s*$"))
            Require("无法弹出安装介质","eject",Plan.Name);
        Require("安装盘已弹出，网络设置未成功。关机后可以重试。","set",Plan.Name,"--network","true","--ssh-port","0");
        return "已弹出安装盘并启用 NAT。可以再次开机。";
    }
}
