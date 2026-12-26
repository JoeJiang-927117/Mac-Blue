# Mac Blue Apple 独立版（Tahoe 26.7.5 + Vulkan 硬件加速）

[下载 MacBlue.exe](downloads/MacBlue.exe) · [自定义盘符脚本 Tahoe.cmd](Tahoe.cmd) · [核对 SHA-256](downloads/SHA256SUMS) · [实机调优与避坑](#实机调优与避坑指南) · [故障排查](#故障排查) · [构建](#构建)

Windows 11 x64 的单文件启动器（内置 `reims-vgpu 2026-12-22`、`QEMU 11.1.90`、`reims-ctl`、`reims-util`、`OpenCore 1.0.8` 与 `OVMF`）。无需安装 VMware、VMware Tools 或全局 QEMU。宿主机仅需就绪 **Windows 虚拟机监控程序平台（WHPX）** 与显卡厂商 **Vulkan 驱动**。macOS 系统在线从 Apple 官方服务器恢复安装。

> **2026-12-26 实机验证记录**：已在 **华硕天选 6 Pro（`FX608JMR`，i7-14650HX + RTX 5060 Laptop 8 GB + 16 GB RAM，Windows 11 x64）** 上完成 **macOS Tahoe 26.7.5（`25G450`）** 全流程实机安装、独显直连 120 Hz 无边框全屏渲染、微信 / Safari / App Store 运行验证。  
> [Apple 的软件许可](https://www.apple.com/legal/sla/)将 macOS 虚拟化限定在符合许可条件的 Apple 品牌硬件上。第三方图形驱动为 Beta，x86-64 客户机需要 **Tahoe 26.4 或更新版本**（实测 Apple 官方目录已下架 26.4，请直接选择「Tahoe 当前版」装 26.7.5）。不建议登录存有重要数据的主力 Apple ID。

## 第一次打开

1. 在 Windows「任务管理器 → 性能 → CPU」确认已启用虚拟化。在「启用或关闭 Windows 功能」勾选「Windows 虚拟机监控程序平台」（Windows Hypervisor Platform）。需要时重启 Windows。启用这一项可能影响其他虚拟机的性能。程序不会改动 Windows 功能或安全策略。
2. 正常关闭其他虚拟机。建议至少 16 GB 内存，启动时保留 10 GiB 可用内存，系统盘至少 80 GiB 空间。每台新虚拟机使用 4 vCPU、8 GiB 内存和 128 GiB 动态虚拟磁盘，实际占用随写入增长。
3. 从可信来源取得 EXE。它没有代码签名。可在下载目录运行 `Get-FileHash .\MacBlue.exe -Algorithm SHA256`，与仓库清单核对。不要关闭安全软件。
4. 打开 EXE，先点 **环境检查**。首次解压并校验组件。通过后返回首页，选择显卡、显示模式和安装来源。默认优先独显，双显卡主机可尝试与屏幕直接相连的那张显卡。点击 **启动 macOS**，阅读新建确认。只有首次新建才获取安装镜像。

### 选择系统

| 首页选项 | 适用情况 | 虚拟机名称 |
| --- | --- | --- |
| Tahoe 当前版 | 推荐。先从 Apple 取得约 1 GB 的恢复环境，进入恢复界面后联网下载当前 Tahoe。具体小版本由 Apple 决定 | `tahoe` |
| Tahoe 26.4 | 需要指定版本，向 Apple 目录查询并下载约 18 GB 的完整安装包。可能已下架，且缺少之后的安全更新 | `tahoe-264` |
| 本地恢复盘 | 自己从 Apple 获得的可引导 Tahoe 恢复盘 IMG 或受支持的 DMG。进入恢复界面后仍需要联网 | `recovery` |
| 本地完整离线盘 | 由 reims-util 制作的完整离线 IMG，或使用原版安装器和 [createinstallmedia](https://support.apple.com/zh-cn/101578) 制作的可引导原始整盘 IMG | `offline` |

**每个选项对应一台独立虚拟机。** 同一选项再次启动会复用系统。切换来源前请关机，切回原选项即可访问原系统。安装失败不会自动切换版本。请保留本地镜像直到完成安装。不能把 PKG、IPSW 或任意 DMG 改名为 IMG。大小和扩展名无法证明镜像内容或来源。

### 安装与再次启动

1. 第一次启动在 macOS 恢复界面选择「磁盘工具 → 显示所有设备」。**仅在确认是新建的空白 QEMU NVMe Ctrl Media 或 QEMU HARDDISK Media（约 137 GB）时**，将其初始化为 GUID 分区图、APFS，命名 `Macintosh HD`。如果看见既有分区或不确定目标，请停止。不要在 Windows 磁盘管理中操作。
2. 退出磁盘工具。在线恢复选「重新安装 macOS Tahoe」，目标选 Macintosh HD。自己用 createinstallmedia 制作的整盘镜像请选择本地安装。指定 26.4 或 reims-util 离线盘请从「实用工具 → 终端」运行下列命令，虚拟机在此期间断网。

```sh
sh /Volumes/Installer/install-macos.sh
```

3. 等待系统重启并进入桌面，创建本地用户。在 macOS 终端运行 `sw_vers` 确认版本。指定 26.4 的目标构建号为 `25E246`。选当前版时应确认实际系统为 26.4 或更新版本。
4. 用 macOS 苹果菜单正常关机，返回启动器，选同一来源，点 **完成安装**。确认后弹出安装介质并启用 NAT，关闭 SSH 端口转发。之后直接点 **启动 macOS**。
5. 按 **Ctrl + Alt + Win** 把系统快捷键交还 Windows。关闭启动器不会关闭已启动的虚拟机。请通过 macOS 正常关机。

## 全屏与画质

| 选项 | 设置 |
| --- | --- |
| 智能全屏 | 启动前读取 Windows 主屏幕尺寸、刷新率和可用内存。屏幕高于 60 Hz、像素数不超过 4096000 且可用内存至少 10 GiB 时，最高 120 Hz。其余情况先用 60 Hz 上限。常见的 16∶10、16∶9 屏幕分别按对应比例适配 |
| 原生全屏 | 取消比例限制，让无边框画面跟随屏幕和实际刷新率。优先用于处理黑边，尤其是非标准比例或外接显示器 |
| 高刷全屏 | 最高 120 Hz，受实际屏幕刷新率限制。高分屏卡顿时先试标准全屏 |
| 标准全屏 | 60 Hz 上限，适合对照测试 |
| 轻量窗口 | 1280×720 或 1280×800 个桌面逻辑单位，60 Hz 上限。实际像素数还受 Windows 缩放影响 |

关机后再切换设置。独立版不使用 VMware 的顶部工具栏。显示模式影响虚拟机向系统提供的刷新率，**不代表游戏或桌面的实际 FPS**。在 macOS「系统信息 → 图形卡/显示器」检查 GPU 和 Metal。在「系统设置 → 显示器」核对分辨率和刷新率。用「开发工具」内的 FrameTest.html 在同一浏览器中比较滚动和动画回调间隔。该测试看不到实际屏幕输出。

- 在「系统设置 → 辅助功能 → 显示」关闭「减弱动态效果」，在「桌面与程序坞」选「神奇效果」试用窗口最小化动画。关闭「增强对比度」和「降低透明度」可恢复系统默认的半透明效果。系统没有独立设置 Dock 和菜单栏透明度百分比的滑块。
- 航拍壁纸通常在锁屏和屏幕保护程序播放，桌面显示静止画面。随时段切换的动态壁纸也不会持续播放视频。
- [图形驱动已知问题](https://github.com/steelbrain/reims-vgpu/blob/2026-12-22.6f5b0c8/docs/known-issues.md) 包括部分 GPU、4K 解码、音画同步和触控板滚动。此版不提供 HDR 输出。

## 实机调优与避坑指南

以下全部来自真实 Windows 11 + RTX 5060 游戏本上的安装与调试经验：

### 1. 不占 C 盘部署（命令行脚本）
`MacBlue.exe` 默认将虚拟盘保存在 C 盘 `%LOCALAPPDATA%\Mac-Blue-Apple\Standalone\data\vms`。若想将虚拟磁盘（装完初始约占 35 GB）放到 **E 盘或 D 盘**，可使用仓库根目录的 [Tahoe.cmd](Tahoe.cmd) / [Tahoe-Setup.ps1](Tahoe-Setup.ps1)：

```powershell
# 1. 环境与显卡检查
.\Tahoe.cmd -Action Check

# 2. 在 E 盘创建 6 核 / 8G 内存 / 128G 动态盘的 Tahoe 26.7.5 虚拟机并启动安装
.\Tahoe.cmd -Action Setup -VMDir "E:\Virtual Machines\tahoe" -Cpus 6 -Memory 8G -Gpu 1 -CreateDesktopShortcut

# 3. 首次进桌面并正常关机后：一键弹盘、清理 2.7 GB 残留 installer.img、切 120 Hz 无边框全屏并建桌面快捷方式
.\Tahoe.cmd -Action Finish -DisplayMode Fullscreen120

# 可选：若 120 Hz 偶发顿挫，可切 60 Hz；若混合显卡模式卡顿，可切核显 (-Gpu 2)
.\Tahoe.cmd -Action Finish -DisplayMode Fullscreen60
.\Tahoe.cmd -Action Gpu -Gpu 2
```

### 2. 双显卡笔记本鼠标极卡 → 切「独显直连（MUX）」
- 许多游戏本在默认混合模式下，内屏接在 Intel 核显上；如果虚拟机使用独显（如 RTX 5060）渲染，每一帧都需跨 PCIe 拷回核显显示，鼠标延迟会非常明显。
- **最佳解法**：在笔记本控制中心（如华硕 Armoury Crate 奥创中心 → GPU 模式）切换到 **「独显输出 / 极速模式（Ultimate）」** 并重启 Windows，实测重启后帧间隔全部稳在 33 ms 以内。
- **省电替代**：出门不插电切回混合模式时，可把虚拟机显卡切换为直连内屏的核显（`--gpu 2`）。

### 3. 开机登录界面“双鼠标、点不动” → 键盘解锁 + 关 FileVault + 自动登录
- macOS Tahoe 安装向导默认开启 **文件保险箱（FileVault）**。开机时在预启动解锁界面，macOS 显卡驱动尚未接管光标，可能出现一黑一白两个鼠标且点击无响应。
- **进桌面方法**：点一下虚拟机窗口标题栏确保焦点在窗口内，直接**用键盘输入开机密码并按回车**。
- **根治方法**：进入桌面后打开 **「系统设置 → 隐私与安全性 → 文件保险箱」关闭**，再到 **「系统设置 → 用户与群组 → 自动登录」选定当前用户**。以后每次开机直接进桌面。

### 4. 图标太小、明暗混色发灰、动态壁纸显示不出
- **图标过小**：打开 **「系统设置 → 显示器」**，选择 **「较大文字」** 或 **`1280×800` / `1440×900`（HiDPI 缩放）**。
- **明暗层次发灰/混色**：`reims-vgpu` 不输出 HDR，且 Tahoe 液态玻璃（Liquid Glass）在 Vulkan 转译时存在广色域/半精度降级。打开 **「系统设置 → 显示器 → 颜色描述文件」** 选 **`sRGB IEC61966-2.1`**，并在 **「辅助功能 → 显示」** 开启 **「增强对比度」**，显示层次会立刻清晰很多。
- **动态壁纸异常**：`reims-vgpu` 对 4K 视频硬解与 NVIDIA 渲染 Lake Tahoe 默认动态壁纸存在上游已知问题，请在 **「系统设置 → 壁纸」** 改用**静态高清壁纸**。
- **无边框全屏 DPI 提示**：若 Windows 开启 150% 缩放且在未登录界面遇到 1.5× 鼠标偏移，开启上述“关 FileVault + 自动登录”直进桌面即可；全屏下按 **`Ctrl + Alt + Win`** 再按 `Alt + Tab` 或 `Win` 键随时切回 Windows。

### 5. 联网与宿主机代理配置
- 虚拟机走虚拟以太网（NAT），菜单栏 Wi-Fi 灰显属正常，国内网站可直接访问。
- 如需在 macOS 中通过 Windows 宿主机的代理软件（如 Clash `127.0.0.1:7897`）访问外网：
  - **方法 A**：宿主机代理软件开启 **「允许局域网连接」** → macOS 打开 **「系统设置 → 网络 → 以太网 → 详细信息 → 代理」** → 勾选 HTTP 与 HTTPS 代理，填服务器 **`10.0.2.2`**、端口 **`7897`**（改为你实际端口）。
  - **方法 B**：宿主机代理软件直接开启 **TUN 模式**，虚拟机自动走代理。

## 故障排查

| 情况 | 处理 |
| --- | --- |
| 旧版下载失败、找不到 26.4 | 选「Tahoe 当前版」，不依赖 26.4 的历史目录。如果必须使用 26.4，需要 Apple 仍提供或已有可信的离线安装盘 |
| 无法连接 Apple | 检查系统时间和网络，查看「运行记录」。当前版仍需 Apple 恢复服务。已有完整离线盘时可手选本地来源 |
| 显卡或虚拟化检测失败 | 确认 BIOS 虚拟化、Windows Hypervisor Platform 已开启并已重启，安装厂商的 Vulkan 驱动。无需关闭内存完整性 |
| 黑屏或闪退 | 查看运行记录和虚拟机目录中的 `logs\qemu.log`。在能正常关机后换另一张显卡或试轻量窗口。系统版本、驱动或 GPU 兼容性都可能影响结果 |
| 校验失败 | 先关机。仅移走错误指出的 runtime 版本文件夹，再重新启动 EXE。请保留 data 和 config |
| 已弹盘但联网设置失败 | 正常关机后再次点「完成安装」。已弹出的安装盘会跳过 |
| 磁盘已满或状态异常 | 先释放宿主磁盘空间，备份数据。程序不会强制关机或自动覆盖虚拟盘 |

本地目录为 `%LOCALAPPDATA%\Mac-Blue-Apple\Standalone`。`runtime` 保存解压组件，`config` 保存注册信息，`data\vms` 保存各台虚拟机。`last.log` 保留最近的界面诊断信息，可能包含本地路径和设备名称，对外分享前请删去个人信息。旧版数据和 VMware 目录不参与创建。

## 构建

独立版使用 C# WinForms 和 .NET Framework。启动器负责资源校验、配置、硬件检查、安装流程与日志。虚拟化由 WHPX 与定制版 QEMU 提供。Vulkan 图形功能来自 reims-vgpu。EXE 中不包含 macOS 或宿主显卡驱动。

在源码根目录使用 Windows PowerShell、Python 3.9+、支持 x64 PE 的 GNU binutils。首次构建使用 `.\Build.ps1 -Fetch`。如需指定工具路径，可加 `-Strip 'C:\mingw64\bin\strip.exe'`。也可将 [pack.py](standalone/pack.py) 中列出的四个源文件放在 `build\assets` 后离线构建。脚本只接受固定的 SHA-256。核验完成的 `build\runtime.zip` 和 `runtime.sha256` 可用 `-UsePacked` 复用。`-Test -OutputDirectory .\build` 在独立目录测试两版应用。

- [reims-vgpu](https://github.com/steelbrain/reims-vgpu/tree/6f5b0c81a8ef8debab47c51e31020919720f5bc6) [上游发行包](https://github.com/steelbrain/reims-vgpu/releases/tag/2026-12-22.6f5b0c8) 提供 [QEMU](https://github.com/steelbrain/qemu-reims-vgpu/tree/992d4da2a182769e482793351482644d0195db60)、[reims-util](https://github.com/steelbrain/reims-util/tree/fbf681d0a988c1fa738de897bc6c75c8158a99ab)、驱动和依赖。保留 x64 所需组件，移除未使用的架构、工具和调试符号，检查加载段及入口不变。许可、版本和第三方清单在 runtime 版本目录内。
- 引导组件采用 [OpenCore 1.0.8](https://github.com/acidanthera/OpenCorePkg/releases/tag/1.0.8) 与 [OcBinaryData](https://github.com/acidanthera/OcBinaryData/tree/32500d5e3313f11cad00351ba1c6f9a4aa6cb0f7)。为了避免首次创建另行下载固件，使用 [Debian OVMF 2025.02-8+deb13u1](https://packages.debian.org/trixie/ovmf) 的普通 4 MiB 固件组合，许可见 `boot/OVMF-License.txt`。每台虚拟机生成自己的引导盘和固件变量文件。
- 用空白测试盘验证过引导盘生成、配置校验和虚拟机创建流程；并已在真实 Windows 11 x64 主机（i7-14650HX + RTX 5060）上完成 **macOS Tahoe 26.7.5** 的全流程安装、Vulkan 加速与无边框全屏实机验证。
