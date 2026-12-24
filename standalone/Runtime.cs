using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

// The upstream release digest is pinned by pack.py. Validate the contents
// on disk independently of the filename, including DLLs and firmware.
internal static class RuntimeBundle
{
    static Stream Embedded(string name)
    {
        var s = typeof(RuntimeBundle).Assembly.GetManifestResourceStream(name);
        if (s == null) throw new IOException("缺少内置组件 " + name);
        return s;
    }

    static string Digest(Stream input)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();
    }

    static void Check(string folder, IDictionary<string,string> hashes)
    {
        var remaining = new HashSet<string>(hashes.Keys, StringComparer.OrdinalIgnoreCase);
        var dirs = new Stack<string>();
        dirs.Push(folder);
        while (dirs.Count > 0) {
            var dir = dirs.Pop();
            if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("组件目录包含链接，已停止。");
            foreach (var sub in Directory.GetDirectories(dir)) dirs.Push(sub);
            foreach (var path in Directory.GetFiles(dir)) {
                string item = path.Substring(folder.Length + 1).Replace('\\','/');
                if (!remaining.Remove(item) || (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("组件目录存在意外文件 " + item);
                using (var stream = File.OpenRead(path))
                    if (Digest(stream) != hashes[item]) throw new IOException("组件校验失败 " + item);
            }
        }
        if (remaining.Count != 0) throw new IOException("组件缺失 " + remaining.First());
    }

    public static string Prepare(string root, Action<string> log)
    {
        var hashes = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        string version;
        using (var list = Embedded("runtime.sha256")) {
            version = Digest(list).Substring(0,16);
            list.Position = 0;
            using (var r = new StreamReader(list,Encoding.UTF8)) {
                string line;
                while ((line = r.ReadLine()) != null) {
                    string item = line.Substring(66);
                    if (item.IndexOfAny(new []{'\\',':','\0'}) >= 0 ||
                        item.Split('/').Any(p => p == "" || p == ".." || p == "."))
                        throw new InvalidDataException("无效的组件路径");
                    hashes.Add(item,line.Substring(0,64));
                }
            }
        }
        var home = Path.Combine(root,"runtime",version);
        if (Directory.Exists(home)) {
            log("正在核对本地运行组件…");
            try { Check(home,hashes); }
            catch (IOException ex) {
                throw new IOException(ex.Message + "\r\n请在虚拟机关机后移走该版本目录再重试，保留 data 和 config。\r\n" + home);
            }
        } else {
            log("首次运行，正在解压内置的 x64 引擎…");
            var staging = Path.Combine(root,"runtime","new-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(staging);
            try {
                using (var data = Embedded("runtime.zip"))
                using (var archive = new ZipArchive(data, ZipArchiveMode.Read)) {
                    foreach (var item in archive.Entries) {
                        if (!hashes.ContainsKey(item.FullName)) throw new InvalidDataException("组件清单与内容不一致");
                        string path = Path.Combine(staging,item.FullName.Replace('/',Path.DirectorySeparatorChar));
                        Directory.CreateDirectory(Path.GetDirectoryName(path));
                        using (var src = item.Open())
                        using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                            src.CopyTo(output);
                    }
                }
                Check(staging,hashes);
                Directory.Move(staging,home);
            } finally {
                if (Directory.Exists(staging)) Directory.Delete(staging,true);
            }
        }
        log("运行组件校验通过，共 " + hashes.Count + " 个文件。");
        return Path.Combine(home,"bin","reims-ctl.exe");
    }
}

internal sealed class Reply
{
    public readonly int Code;
    public readonly string Output;
    public Reply(int code, string output) { Code = code; Output = output; }
}

internal sealed class Controller
{
    readonly string executable, root;
    readonly Action<string> log;

    public Controller(string ctl, string folder, Action<string> output)
    {
        executable = ctl;
        root = folder;
        log = output;
    }

    // One argument per value. Never use cmd.exe, a shell or string interpolation for user paths.
    internal static string Quote(string token)
    {
        if (token.IndexOfAny(new []{'"','\0','\n','\r'}) >= 0)
            throw new ArgumentException("路径或参数中含有非法字符。");
        return "\"" + token + new string('\\',token.Length-token.TrimEnd('\\').Length) + "\"";
    }

    internal ProcessStartInfo Info(string[] args)
    {
        var psi = new ProcessStartInfo {
            FileName = executable, WorkingDirectory = Path.GetDirectoryName(executable),
            Arguments = String.Join(" ",args.Select(Quote).ToArray()),
            CreateNoWindow = true, UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
        };
        var vars = psi.EnvironmentVariables;
        foreach (var key in new [] {"REIMS_CTL_UTIL","REIMS_CTL_QEMU","REIMS_VGPU_WINDOW"})
            vars.Remove(key);
        vars["REIMS_CTL_CONFIG_DIR"] = Path.Combine(root, "config");
        vars["REIMS_CTL_DATA_DIR"] = Path.Combine(root, "data");
        return psi;
    }

    internal ProcessStartInfo BootInfo(string output)
    {
        var args = new List<string> {"opencore", "--no-ovmf", "--prev-lang", "zh-Hans:252"};
        foreach (var name in new [] {"Graft", "ReimsGraphics", "RgfxGate"}) {
            args.Add("--add-kext");
            args.Add(@"..\guest\prebuilt\" + name + ".kext,20.0.0");
        }
        args.Add("-o");
        args.Add(output);
        var info = Info(args.ToArray());
        info.FileName = Path.Combine(info.WorkingDirectory,"reims-util.exe");
        info.EnvironmentVariables["XDG_CACHE_HOME"] = Path.GetFullPath(
            Path.Combine(info.WorkingDirectory,"..","cache"));
        return info;
    }

    public Reply Run(params string[] args)
    {
        if (args[0] != "create") return Call(Info(args),args[0] != "list");
        // Build a fresh boot image per VM. reims-ctl copies all three files
        // before it registers the VM, so no firmware state is shared.
        var dir = Path.Combine(root,"new-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try {
            log("正在本地准备独立引导盘和图形驱动…");
            var image = Path.Combine(dir, "opencore.qcow2");
            var boot = BootInfo(image);
            foreach (string file in new [] {"OVMF_CODE.fd","OVMF_VARS.fd"})
                File.Copy(Path.Combine(boot.WorkingDirectory,"..","boot",file), Path.Combine(dir,file));
            if (Call(boot,false).Code != 0 || !File.Exists(image))
                throw new IOException("生成引导盘失败，请核对组件和可用磁盘空间。");
            return Call(Info(args.Concat(new [] {"--opencore",image}).ToArray()), true);
        } finally {
            if (Directory.Exists(dir)) Directory.Delete(dir,true);
        }
    }

    Reply Call(ProcessStartInfo info, bool verbose)
    {
        var text = new StringBuilder();
        using (var proc = new Process { StartInfo = info }) {
            proc.OutputDataReceived += delegate(object s, DataReceivedEventArgs ev) {
                if (ev.Data == null) return;
                if (!verbose || text.Length < 16384) text.AppendLine(ev.Data);
                if (verbose) log(ev.Data);
            };
            proc.ErrorDataReceived += delegate(object s, DataReceivedEventArgs ev) {
                if (ev.Data != null && !ev.Data.StartsWith("SMBIOS:",StringComparison.OrdinalIgnoreCase))
                    log(ev.Data);
            };
            proc.Start();
            proc.StandardInput.Close();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            proc.WaitForExit();
            return new Reply(proc.ExitCode, text.ToString());
        }
    }
}
