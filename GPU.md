# 独立的 Vulkan 图形加速试用版

**只想全屏运行原有 Mac，请用 [Start.cmd](README.md)。** 这个入口为希望验证图形加速的用户准备。它使用第三方 Beta 软件，可能出现驱动异常、卡顿或数据丢失。请使用测试数据，不要存放唯一副本。请先核对 [Apple 的软件许可](https://www.apple.com/legal/sla/)，macOS 虚拟化仅限符合许可条件的 Apple 品牌硬件。

## 为什么单独创建虚拟机

[OC4VM](https://github.com/DrDonk/OC4VM/tree/3.0.1) 明确说明了非 Apple 硬件上 Apple 半虚拟化 GPU 的限制。[QEMU 自带的 Apple 显卡实现](https://github.com/qemu/qemu/blob/master/hw/display/apple-gfx.m) 依赖 macOS 宿主框架。[reims-vgpu](https://github.com/steelbrain/reims-vgpu/tree/2026-12-22.6f5b0c8) 采用了另一条路径，客户机的图形驱动、专用 QEMU 设备和 [metal2vulkan](https://github.com/steelbrain/metal2vulkan) 共同把图形工作送给 Windows 的 Vulkan 驱动。它的 x86-64 驱动要求 macOS 26.4 或更高版本，不能直接装进现有 VMware Sequoia。

## 26.4 的安装来源

此入口为新虚拟机指定 **Tahoe 26.4（25E246）**。只影响首次安装，不会对装好的系统降级或阻止日后升级。旧的 `mba-tahoe` 仍可从「管理虚拟机」打开。26.4 缺少后来的安全更新。这个版本不保证 Apple 账号登录，[Apple 的 iCloud 虚拟化支持](https://developer.apple.com/documentation/virtualization/using-icloud-with-macos-virtual-machines)不覆盖本 Windows 方案。

- 默认通过 reims-ctl 的 `--macos 26.4 --offline --network false` 查询 Apple 目录。主机联网获取约 18 GB 的完整安装包和恢复环境，虚拟机断网以避免安装期间更新。找不到 26.4 会停止。不会转到最新版本的在线恢复安装。
- [SOFA 历史记录](https://github.com/macadmins/sofa/blob/ef7c949f26b822de2cc052cd4674e13589a74986/v1/macos_data_feed.json)列出的 Apple 产品编号为 `122-10756`，但检查时的[近期目录](https://github.com/macadmins/sofa/blob/main/v1/macos_data_feed.json)已没有 26.4。Apple 是否仍提供文件以实际请求为准。项目不包含 macOS 镜像。
- 如果此前用 reims-util 制作过 26.4 完整离线镜像，可将 `macOS-Tahoe-26.4-25E246-offline-installer.img` 放在 EXE 旁。若用脚本启动，则放在 TryGPU.ps1 旁。也接受自己从 Apple 26.4 原版安装器通过 [createinstallmedia](https://support.apple.com/zh-cn/101578) 制作的**可引导原始整盘镜像**，名称为 `macOS-Tahoe-26.4-25E246-createinstallmedia.img`。该路径未实机验证。文件名和大小无法验证内容，只在确认来源及版本后输入 y。不要把 PKG、IPSW 或 DMG 直接改名为 IMG。弹盘前保留原文件。
- 若没有可信镜像且 Apple 目录不提供 26.4，此入口无法完成安装。可继续用原来的虚拟机，无需删盘。

### 只有旧版 Apple 安装包时

[Apple CDN 上的历史 InstallAssistant.pkg 地址](https://swcdn.apple.com/content/downloads/48/33/122-10756-A_YQ9DW48PY4/y7tlsqmgdnno1pkaf137h2l3gmq0t0ywaz/InstallAssistant.pkg)来自上述 SOFA 记录。该链接在本次云端检查中受网络限制，未确认仍能下载。记录大小为 18,245,968,224 字节。若 Apple 已停止提供，切勿从陌生网盘下载预装系统。

若能从 Apple 取得原版包，可在支持的 Mac 上检查签名并提取安装器。以下备用路径需要 macOS，Windows 无法直接用 PKG 引导。

1. 在 Mac 上用 `pkgutil --check-signature` 检查包，仅在确认是受信任的 Apple 软件更新签名且版本无误后打开。安装包会把安装器放进「应用程序」。如有同名应用，请先核对版本，避免覆盖。
2. 用磁盘工具新建一个 **32 GB 的空白读写磁盘映像**，选 GUID 分区图、Mac OS 扩展（日志式），卷名取一个唯一名称。保存在空间充足的位置。按 [Apple 创建可引导安装器的步骤](https://support.apple.com/zh-cn/101578) 使用 Tahoe 的 createinstallmedia。它会抹掉目标卷，请只指定刚创建的空白映像卷。若无法确认目标或工具拒绝映像，立即停止。
3. 弹出完成的安装映像，用磁盘工具的「转换」将整个映像导出为 DVD/CD 主映像（UDTO）。将输出的原始 CDR 整盘文件命名为 `macOS-Tahoe-26.4-25E246-createinstallmedia.img`，复制到 EXE 旁。保留原始文件，直到虚拟机验证安装成功。

## 启动步骤

1. 退出其他虚拟机。Windows 11 x64 需要启用 BIOS 虚拟化、安装显卡厂商提供的 Vulkan 驱动，并启用 **Windows Hypervisor Platform**。可按 `Win + R` 运行 `optionalfeatures` 检查这项功能。启用后需要重启，也可能改变原 VMware 使用的虚拟化后端和性能。脚本不修改 Windows 功能或安全设置。
2. 双击 **MacBlue-GPU.exe** 或 **TryGPU.cmd**。第一次确认后，脚本获取[指定版本](https://github.com/steelbrain/reims-vgpu/releases/tag/2026-12-22.6f5b0c8)的 Windows x86-64 预编译包，按上游 SHA-256 校验后解压。约需下载 358 MiB，解压后约 1.6 GiB。也可手动下载该版本的 `reims-vgpu-2026-12-22.6f5b0c8-windows-x86_64.zip` 放到启动器旁。上游首选支持方式是源码构建，本脚本为方便本机试用选择了预编译包。
3. 查看 `doctor` 和 `gpus` 结果。预编译包没有源码更新记录，因此允许特定的 `FAIL checkout: no install record` 提示。其他检测失败会停止。检测通过只说明发现了所需组件。截图里的 8 GB 显存无法确定显卡型号和驱动兼容性。
4. 确认后，脚本新建 **mba-tahoe-26-4**，使用 4 vCPU、8 GiB 内存、128 GiB 动态盘、自动选择 GPU、全屏和自动刷新率。文件在 `%LOCALAPPDATA%\Mac-Blue-Apple\Reims` 下。建议至少预留 80 GiB 空间。
5. 在**新虚拟机的 macOS 恢复界面**打开磁盘工具，选择「显示所有设备」，核对空白的 QEMU HARDDISK Media（约 137 GB），仅将这块新虚拟盘初始化为 GUID 分区图、APFS，命名 Macintosh HD。若看到已有数据或无法确认目标，请停止。不要在 Windows 磁盘管理中操作。
6. 关闭磁盘工具。如果使用 reims-util 制作的离线盘，在「实用工具 → 终端」运行下面的命令。如果使用自己制作的 createinstallmedia 整盘镜像，选择本地安装 macOS Tahoe。两种方式都不要选择在线恢复。

```sh
sh /Volumes/Installer/install-macos.sh
```

7. 进入桌面后在终端运行 `sw_vers`，确认 ProductVersion 为 26.4、BuildVersion 为 25E246。在 macOS 中正常关机，然后在启动器点「完成安装并联网」，输入 y 确认弹出安装盘并恢复 NAT，不开放 SSH 端口。再次启动后可从 Safari 下载支持 Intel 的软件。若弹盘成功但联网设置失败，关机状态下可重试。**Ctrl + Alt + Win** 把快捷键交还 Windows。不要用 Turn Off 强制断电。

## 管理和画质

在 **MacBlue-GPU.exe** 中点「环境检查」验证组件，点「管理虚拟机」进入上游管理界面。新建时应用所选模式，已有虚拟机仅在关机时接受显示修改。「保留已有设置」沿用最近保存的配置。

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

# 首次进入桌面并正常关机后弹出安装盘，启用 NAT
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\TryGPU.ps1 -Action Eject

# 打开上游管理界面，可选 GPU、刷新率、声音、分辨率或管理快照
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\TryGPU.ps1 -Action Manage
```

- 在 macOS「系统信息 → 图形卡/显示器」中查看显卡和 Metal 支持，再在「系统设置 → 显示器」确认分辨率与刷新率。高刷屏第一次进入桌面可能仍是 60 Hz。只选择当前屏幕提供的刷新率。不要在这个版本里安装 VMware Tools 或运行 Smooth.command。
- 多显卡默认偏向独显。出现异常时可在管理界面改用另一块 GPU，关机后再启动，比较同一场景。先确认 60 Hz 稳定，再尝试更高刷新率。用 [FrameTest.html](FrameTest.html) 做同浏览器对比，另行检查滚动、声音同步、视频、睡眠唤醒及常用应用。不要只看显示器的刷新率。
- [上游已知问题](https://github.com/steelbrain/reims-vgpu/blob/2026-12-22.6f5b0c8/docs/known-issues.md) 涉及 Windows 音画同步、4K 解码、触控板滚动、蓝牙和部分 GPU。该版本不提供 HDR 输出。Apple 账号、iMessage、隔空投送、接力、受保护视频以及 Apple 芯片专属功能均不能承诺可用。
- 若要回到 VMware，请先在 Tahoe 内关机，再双击 Start.cmd。无需改动原虚拟机。

## 兼容启动

仅在已安装的 Tahoe 26.4（25E246）上尝试。先确认普通启动可用并记录应用表现，正常关机后点「兼容启动」，也可执行以下命令。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\TryGPU.ps1 -Action Compat
```

此入口要求已弹出安装盘、虚拟机已关机、使用默认 CPU 型号与标志、reims-vgpu 图形设备且没有额外 QEMU 参数。它只向本次 `reims-ctl start` 传递 CPU 属性，不保存 CPU 设置。显示模式仍按原规则保存。保留 WHPX、q35、GPU 选择及频率报告，不再追加第二组 CPU 或机器参数。安装、恢复和普通启动请用「启动 macOS」。

本版使用 [reims-util fbf681d](https://github.com/steelbrain/reims-util/blob/fbf681d0a988c1fa738de897bc6c75c8158a99ab/src/opencore/config.rs) 生成的 OpenCore 1.0.8 配置。默认的两条配套内核补丁已覆盖 Darwin 25.4.0 的版本范围，未限定为仅在该版本运行。GPU 扩展依次为 Graft、ReimsGraphics、RgfxGate。保留该配置，不叠加 Lilu、VMHide 或重复补丁，不改写现有 EFI 镜像。

在 macOS 终端用 `sw_vers`、`uname -r`、`sysctl kern.hv_vmm_present` 和 `sysctl machdep.cpu.features` 分别记录两个模式的结果。内核报告值和应用直接读取的 CPUID 可能不同。[WHPX](https://github.com/steelbrain/qemu-reims-vgpu/blob/992d4da2a182769e482793351482644d0195db60/target/i386/whpx/whpx-all.c#L2989) 在部分配置下会重新置位。请对比目标应用、Metal、视频解码、网络和时钟。若有异常，正常关机后用「启动 macOS」恢复默认 CPU 行为。尚未在 Windows 实机上验证此模式。

## 验证范围

`tests/Test-GPU.ps1` 模拟 Windows 主机与 reims-ctl 的状态变化。传入 `-ZipPath` 指向上游 ZIP 可额外测试真实发布包的校验、解压及损坏检测。实际显卡渲染、整机稳定性与应用兼容性必须在有 WHPX 和 Vulkan 的 Windows 主机上验证。

Linux 下可用 Python 3、mtools、同版本 reims-vgpu 的 Linux x86-64 解压目录和 OpenCore 1.0.8 的校验器生成临时镜像并检查实际的配置。首次生成时 reims-util 会下载并校验 OpenCore 和 OcBinaryData。以下两条命令分别用于新建测试镜像和检查已提取的原版配置。

```bash
bash tests/test-opencore.sh /path/to/reims-vgpu-2026-12-22.6f5b0c8-linux-x86_64 /path/to/ocvalidate.linux
python3 tests/test-opencore.py /path/to/config.plist --ocvalidate /path/to/ocvalidate.linux
```

检查包括字典键唯一性、扩展顺序、补丁完整性、Darwin 版本范围和 CPUID 掩码。配置校验不能证明补丁在指定系统构建上命中。
