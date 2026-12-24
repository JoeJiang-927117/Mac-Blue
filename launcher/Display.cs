using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed partial class Launcher
{
    // DEVMODEW, including the display union. Windows reports output pixels here
    // even when WinForms is using the primary monitor's DPI on a second screen.
    [StructLayout(LayoutKind.Explicit, Size = 220)]
    struct DisplayData
    {
        [FieldOffset(68)] public ushort Size;
        [FieldOffset(172)] public int Width;
        [FieldOffset(176)] public int Height;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplaySettings(string device, int index, ref DisplayData mode);

    Size OutputSize(out bool estimated)
    {
        var screen = Screen.FromControl(this);
        var mode = new DisplayData { Size = (ushort)Marshal.SizeOf(typeof(DisplayData)) };
        estimated = !Windows || !EnumDisplaySettings(screen.DeviceName,-1,ref mode)
                    || mode.Width <= 0 || mode.Height <= 0;
        return estimated ? screen.Bounds.Size : new Size(mode.Width,mode.Height);
    }

    public static Size[] DisplaySizes(int width, int height)
    {
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException();
        var sizes = new List<Size> { new Size(width,height) };
        // Prefer common VMware modes. Round only the short side on unusual panels.
        bool portrait = width < height;
        int longer = Math.Max(width,height), shorter = Math.Min(width,height);
        foreach (int target in new [] { 1920, longer < 1720 ? 1440 : 1600, 1280 }) {
            if (target > longer * .94) continue;
            int side = (int)Math.Round(target * (double)shorter / longer / 2) * 2;
            if (side < 720) continue;
            sizes.Add(portrait ? new Size(side,target) : new Size(target,side));
            if (sizes.Count == 3) break;
        }
        return sizes.ToArray();
    }

    Panel display;
    Label outputLabel, advice, copied;
    CheckBox accessibility;
    readonly EngravedButton[] presets = new EngravedButton[3];
    readonly Label[] pixelLabels = new Label[3];
    Size[] sizes;
    int preset;

    static string Dimensions(Size size)
    {
        return size.Width + " × " + size.Height;
    }

    void SelectPreset(int index)
    {
        preset = index;
        for (int i=0; i<sizes.Length; i++) {
            var button = presets[i];
            button.Style = i == index ? Finish.Launch : Finish.Outline;
            button.Invalidate();
        }
        advice.Text = index == 0
            ? "全屏收起工具栏，关闭拉伸，优先看清文字和细线。"
            : "先试原大小窗口。全屏等比放大时，文字可能略软。";
        copied.Text = "先关闭 VMware「自动适应客户机」，再到 Mac 终端执行。";
    }

    void ShowDisplay()
    {
        bool estimated;
        Size output = OutputSize(out estimated);
        sizes = DisplaySizes(output.Width,output.Height);
        outputLabel.Text = (estimated ? "屏幕估算  " : "Windows 输出  ") + Dimensions(output)
            + "    ·    每帧像素对比";
        string[] titles = {"清晰", "均衡", "轻量"};
        for (int i=0; i<presets.Length; i++) {
            presets[i].Visible = pixelLabels[i].Visible = i < sizes.Length;
            if (i >= sizes.Length) continue;
            Size size = sizes[i];
            int percent = (int)Math.Round(100 * (1 - (double)size.Width * size.Height / output.Width / output.Height));
            presets[i].Text = titles[i] + "      " + Dimensions(size);
            pixelLabels[i].Text = i == 0 ? "屏幕原尺寸" : "减少 " + percent + "%";
        }
        SelectPreset(sizes.Length > 1 ? 1 : 0);
        ShowPage(display);
        presets[preset].Focus();
    }

    void CopyDisplay()
    {
        bool estimated;
        if (OutputSize(out estimated) != sizes[0]) {
            ShowDisplay();
            copied.Text = "屏幕尺寸已变化。请确认新档位后再复制。";
            return;
        }
        Size size = sizes[preset];
        string command = DisplayCommand(size.Width,size.Height);
        if (accessibility.Checked)
            command += " && /usr/bin/open 'x-apple.systempreferences:com.apple.Accessibility-Settings.extension'";
        Clipboard.SetText(command);
        copied.Text = "已复制 " + Dimensions(size) + "。在 Mac 终端选「编辑 → 粘贴」并回车。";
    }

    void BuildDisplay()
    {
        display = new Panel { Bounds = new Rectangle(438,140,451,442), Visible = false };
        Controls.Add(display);
        Caption(display,"画质与流畅度",13,0,300,40,16,Palette.Light,true);
        ActionButton(display,"返回   ›",334,5,105,32,Finish.Link,delegate { ShowPage(null); });
        outputLabel = Caption(display,"",13,41,426,28,10,Palette.Soft);
        for (int i=0; i<presets.Length; i++) {
            int index = i, top = 81 + 53*i;
            presets[i] = ActionButton(display,"",13,top,278,43,Finish.Outline,
                delegate { SelectPreset(index); });
            pixelLabels[i] = Caption(display,"",301,top,128,43,10,Palette.Gold);
            pixelLabels[i].TextAlign = ContentAlignment.MiddleCenter;
        }
        advice = Caption(display,"",13,237,426,29,10,Palette.Light);
        accessibility = new CheckBox {
            Text = "同时打开辅助功能，在「显示」中手动减弱动态效果",
            Checked = true, Bounds = new Rectangle(16,272,422,32),
            ForeColor = Palette.Light, Font = new Font(Typeface,10)
        };
        display.Controls.Add(accessibility);
        copied = Caption(display,"",13,308,426,48,9.5f,Palette.Gold);
        ActionButton(display,"复制终端命令",13,371,251,50,Finish.Launch,delegate { CopyDisplay(); });
        ActionButton(display,"打开工具目录",277,371,162,50,Finish.Outline,delegate { Open(ExportTools()); });
    }
}
