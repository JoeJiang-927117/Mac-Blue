# 独立的 Vulkan 图形加速试用版

**只想全屏运行原有 Mac，请用 [Start.cmd](README.md)。** 这个入口为希望验证图形加速的用户准备。它使用第三方 Beta 软件，可能出现驱动异常、卡顿或数据丢失。请使用测试数据，不要存放唯一副本。请先核对 [Apple 的软件许可](https://www.apple.com/legal/sla/)，macOS 虚拟化仅限符合许可条件的 Apple 品牌硬件。

## 为什么单独创建虚拟机

[OC4VM](https://github.com/DrDonk/OC4VM/tree/3.0.1) 明确说明了非 Apple 硬件上 Apple 半虚拟化 GPU 的限制。[QEMU 自带的 Apple 显卡实现](https://github.com/qemu/qemu/blob/master/hw/display/apple-gfx.m) 依赖 macOS 宿主框架。[reims-vgpu](https://github.com/steelbrain/reims-vgpu/tree/2026-12-22.6f5b0c8) 采用了另一条路径，客户机的图形驱动、专用 QEMU 设备和 [metal2vulkan](https://github.com/steelbrain/metal2vulkan) 共同把图形工作送给 Windows 的 Vulkan 驱动。它的 x86-64 驱动要求 macOS 26.4 或更高版本，不能直接装进现有 VMware Sequoia。

## 启动步骤

1. 退出其他虚拟机。Windows 11 x64 需要启用 BIOS 虚拟化、安装显卡厂商提供的 Vulkan 驱动，并启用 **Windows Hypervisor Platform**。可按 `Win + R` 运行 `optionalfeatures` 检查这项功能。启用后需要重启，也可能改变原 VMware 使用的虚拟化后端和性能。脚本不修改 Windows 功能或安全设置。
2. 双击 **TryGPU.cmd**。第一次确认后，脚本获取[指定版本](https://github.com/steelbrain/reims-vgpu/releases/tag/2026-12-22.6f5b0c8)的 Windows x86-64 预编译包，按上游 SHA-256 校验后解压。约需下载 358 MiB，解压后约 1.6 GiB。也可手动下载该版本的 `reims-vgpu-2026-12-22.6f5b0c8-windows-x86_64.zip` 放到启动器旁。上游首选支持方式是源码构建，本脚本为方便本机试用选择了预编译包。
3. 查看 `doctor` 和 `gpus` 结果。预编译包没有源码更新记录，因此允许特定的 `FAIL checkout: no install record` 提示。其他检测失败会停止。检测通过只说明发现了所需组件。截图里的 8 GB 显存无法确定显卡型号和驱动兼容性。
4. 再次确认后，脚本准备 **mba-tahoe**，使用 4 vCPU、8 GiB 内存、128 GiB 动态虚拟盘、自动选择 GPU、无边框全屏及自动刷新率。恢复镜像约 1 GB，后续系统安装还会继续下载。程序和独立数据分别保存在 `%LOCALAPPDATA%\Mac-Blue-Apple\Reims` 下的版本目录、`config` 和 `data`。请为安装和更新留足空间。试用入口不会导入、转换或修改原 VMware 磁盘。
5. 在**新虚拟机的 macOS 恢复界面**打开磁盘工具，选择「显示所有设备」，核对空白的 QEMU HARDDISK Media（约 137 GB），仅将这块新虚拟盘初始化为 GUID 分区图、APFS，命名 Macintosh HD。若看到已有数据或无法确定目标，请停止操作。关闭磁盘工具并安装 Tahoe。不要在 Windows 磁盘管理中执行这些操作。
6. 安装完成后正常关机。在脚本目录运行下方的 `Eject` 命令弹出安装盘，下次双击 **TryGPU.cmd** 即可启动已有系统。按 **Ctrl + Alt + Win** 把快捷键交还 Windows。关机请用 macOS 菜单，关闭窗口并选择 Turn Off 会强制断电。

## 管理和画质

在 **MacBlue-GPU.exe** 中点击「环境检查」可验证组件。安装完成并正常关机后点「弹出安装盘」。点击「管理」进入上游管理界面。新建时应用所选模式，已有虚拟机仅在关机时接受显示修改。若已运行，请先在 macOS 中正常关机。选择「保留已有设置」会沿用最近保存的配置。

| 图形界面选项 | PowerShell 的 `-DisplayMode` | 行为 |
| --- | --- | --- |
| 保留已有设置 | `Keep` | 默认。新建时全屏、自动刷新率 |
| 自动全屏 | `Native` | 无边框，恢复显示器提供的刷新率 |
| 60 Hz 全屏 | `Steady` | 建议先用此档检查稳定性 |
| 120 Hz 全屏 | `High` | 设置 120 Hz 上限，屏幕刷新率更低时相应降低 |
| 两种 60 Hz 窗口 | `Wide` 或 `Tall` | 初始窗口分别为 1600×900 或 1600×1000 个桌面逻辑单位，适合降低高分屏负载 |

刷新率只表示向系统提供的显示模式，无法说明每秒实际绘制的帧数。窗口会跟随缩放，实际像素数取决于 Windows 显示设置。全屏时可在 macOS「显示器」里试用同宽高比的较低分辨率，对比清晰度和帧间隔。

在解压目录的 Windows PowerShell 中按需执行，命令沿用同一套隔离目录。

```powershell
# 只检测设备，不创建虚拟机
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\TryGPU.ps1 -Action Check

# 安装完成后弹出恢复盘
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\TryGPU.ps1 -Action Eject

# 打开上游管理界面，可选 GPU、刷新率、声音、分辨率或管理快照
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\TryGPU.ps1 -Action Manage
```

- 在 macOS「系统信息 → 图形卡/显示器」中查看显卡和 Metal 支持，再在「系统设置 → 显示器」确认分辨率与刷新率。高刷屏第一次进入桌面可能仍是 60 Hz。只选择当前屏幕提供的刷新率。不要在这个版本里安装 VMware Tools 或运行 Smooth.command。
- 多显卡默认偏向独显。出现异常时可在管理界面改用另一块 GPU，关机后再启动，比较同一场景。先确认 60 Hz 稳定，再尝试更高刷新率。用 [FrameTest.html](FrameTest.html) 做同浏览器对比，另行检查滚动、声音同步、视频、睡眠唤醒及常用应用。不要只看显示器的刷新率。
- [上游已知问题](https://github.com/steelbrain/reims-vgpu/blob/2026-12-22.6f5b0c8/docs/known-issues.md) 涉及 Windows 音画同步、4K 解码、触控板滚动、蓝牙和部分 GPU。该版本不提供 HDR 输出。Apple 账号、iMessage、隔空投送、接力、受保护视频以及 Apple 芯片专属功能均不能承诺可用。
- 若要回到 VMware，请先在 Tahoe 内关机，再双击 Start.cmd。无需改动原虚拟机。

## 验证范围

`tests/Test-GPU.ps1` 模拟 Windows 主机与 reims-ctl 的状态变化。传入 `-ZipPath` 指向上游 ZIP 可额外测试真实发布包的校验、解压及损坏检测。实际显卡渲染、整机稳定性与应用兼容性必须在有 WHPX 和 Vulkan 的 Windows 主机上验证。
