# Mac-Blue-Apple

在 Windows 11 x64 上双击 `Start.cmd`，为 Intel 电脑准备 [OC4VM 3.0.1](https://github.com/DrDonk/OC4VM/releases/tag/3.0.1) 的 VMware 虚拟机和 macOS 15 Sequoia 恢复盘。脚本打开 VMware 后，你还需要开机并在恢复界面完成联网安装。

> 这是社区方案。Apple 的 [macOS 软件许可](https://www.apple.com/legal/sla/) 将虚拟化限定在符合许可条件的 Apple 品牌硬件上。请在使用前确认许可。非 Apple 硬件无法使用 Apple 半虚拟化 GPU，图形性能和 Apple 账号功能会受限。

## 第一次使用

1. 安装 [VMware Workstation Pro](https://knowledge.broadcom.com/external/article/368667/) 17.6 或更新版本，首次打开一次，完成初始设置。按 `Ctrl + Shift + Esc`，在「性能 → CPU」确认虚拟化已启用。建议主机有 16 GB 内存，虚拟机所在分区至少有 80 GB 可用空间。
2. [下载脚本 ZIP](https://github.com/JoeJiang-927117/Mac-Blue-Apple/archive/refs/heads/main.zip)，确认来源后解压整个文件夹。保留 `Start.cmd` 与 `Setup.ps1` 在同一目录。无需管理员身份启动脚本。
3. 双击 **Start.cmd**。缺少 QEMU 时，输入 `y` 可以通过 WinGet 安装，Windows 可能要求管理员确认。也可以先手动安装 [QEMU for Windows](https://www.qemu.org/download/#windows)，保证 `qemu-img.exe` 在 PATH 或默认安装目录中。
4. 等待脚本打开 VMware。点击「开启此虚拟机」，在 OpenCore 界面选择 **macOS Base System**，或等待自动引导。若 VMware 询问虚拟机来源，新建副本可选「我已复制该虚拟机」。
5. 确认恢复界面显示 **重新安装 macOS Sequoia**，选择 **Macintosh HD**。模板系统盘已经分区，无需抹盘。保持联网，允许多次自动重启。初次设置可跳过 Apple 账号。完成后关机，建议拍摄快照。

图文参考：[准备恢复盘](https://github.com/DrDonk/OC4VM/wiki/Before-Installation) · [安装系统](https://github.com/DrDonk/OC4VM/wiki/Installing-macOS) · [安装后设置](https://github.com/DrDonk/OC4VM/wiki/After-Installation)

## 让窗口拖动和滚动更顺畅

已有虚拟机可以直接从这里开始，无需重装。请先在虚拟机完全关机后拍摄快照。以下步骤都可以撤销。

1. **在 Windows 上**，接通笔记本电源，使用 SSD，关闭暂时不用的大型应用。8 GiB 虚拟机开机前，建议让 Windows 有约 10 GiB 可用内存。脚本会报告当前值。保留 4 个虚拟 CPU 即可。新版按 [OC4VM 建议](https://github.com/DrDonk/OC4VM/wiki/CPUs-and-Cores) 设为 2 个处理器、每个 2 核。旧版虚拟机可在关机后于「编辑虚拟机设置 → 处理器」手动调整。
2. **在 macOS 桌面上**，用访达按 `Shift + Command + G`，输入 `/Volumes/OPENCORE/OC4VM/iso/`。打开 `darwin.iso`，安装 VMware Tools 并重启 macOS。只在系统确认安装来源可信时继续。
3. **在 VMware 的「查看」菜单**，关闭自动适应客户机大小（Autofit Guest），避免拖动 VMware 窗口时把分辨率又调高。先用单显示器、窗口模式。
4. **在 macOS 里**下载并解压本仓库的 ZIP，进入解压目录，双击 `Smooth.command`。也可以用终端输入 `/bin/bash` 和一个空格，拖入该文件再回车。脚本调用 VMware Tools 请求 **1600×900** 并检查实际分辨率，不需要管理员权限。重启后设置可能复原。
5. 在 macOS「系统设置 → 辅助功能 → 显示」打开「减弱动态效果」和「降低透明度」。选择静态壁纸。在「桌面与程序坞」把最小化效果改成「缩放」。这些偏好设置需要手动调整，可以随时改回。

1600×900 比 1920×1080 每帧少约 31% 的像素。若仍卡顿，试用 1280×720。若更看重清晰度，试用 1920×1080。在 macOS 终端进入解压目录，按需执行其中一条。

```bash
/bin/bash Smooth.command 1280x720
/bin/bash Smooth.command 1600x900
/bin/bash Smooth.command 1920x1080
```

如需恢复跟随窗口的分辨率，请重新打开 Autofit Guest。以上调整无法补足 Metal 图形加速。首次安装后的系统索引也会临时占用 CPU 和磁盘。

**实机确认**。等索引完成后，在相同窗口大小下各试一次 1080p 和 900p。连续滚动同一网页、拖动访达窗口并切换应用，观察 Windows 任务管理器的可用内存和磁盘活动。持续使用 30 分钟，完成两次正常关机再开机，确认没有卡死、异常重启或磁盘错误。若长时间磁盘满载且内存偏低，先关闭宿主应用。若只有高分辨率下的动画卡顿，优先降低分辨率。

## 配置与文件

| 项目 | 默认值 |
| --- | --- |
| 虚拟机位置 | `%USERPROFILE%\Virtual Machines\Mac-Blue-Apple\macos.vmx` |
| 虚拟 CPU / 内存 | 2 × 2 核，共 4 vCPU / 8192 MiB |
| 网络 | NAT |
| 系统盘 | SATA 0:0，模板自带 500 GiB 稀疏磁盘，随写入增长 |
| 恢复盘 | SATA 0:2，`sequoia.vmdk` |

磁盘上限可能大于 Windows 的可用空间。请监控宿主分区剩余空间，快照也会占用磁盘。脚本不更改 Windows 安全设置，不修改 VMware 程序，不格式化物理磁盘。

创建时，脚本使用 QEMU 比对恢复盘和原镜像的内容。重复运行会先检查 VMware 锁、磁盘文件和主机可用资源，再打开现有配置。不会重写已有虚拟机。若安装完成后按上游说明移除了恢复盘，脚本仍可正常打开虚拟机。若报告锁定，先确认虚拟机是否已经运行，请勿手动删除锁文件。

目标目录存在但没有 `macos.vmx` 时，脚本会停止。若想创建第二台虚拟机，请在解压目录的 PowerShell 中指定另一个尚不存在的目录。以下示例还会跳过自动打开 VMware。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Setup.ps1 -VMDirectory 'D:\VMs\Sequoia' -NoLaunch
```

## 下载与排错

- **Windows 提示脚本未签名**。确认下载来自本仓库并审查脚本后，可在下载的 ZIP 属性中勾选「解除锁定」再重新解压。如果组织策略禁止运行，请联系管理员。启动器仅为当前 PowerShell 进程指定 RemoteSigned。
- **GitHub 下载慢或失败**。手动下载 [oc4vm-3.0.1.zip](https://github.com/DrDonk/OC4VM/releases/download/3.0.1/oc4vm-3.0.1.zip)（约 265 MiB），不要解压，放在 `Start.cmd` 旁重试。脚本对本地和在线包都校验[上游发布的 SHA-512](https://github.com/DrDonk/OC4VM/releases/download/3.0.1/oc4vm-3.0.1.sha512)。校验失败时请重新获取原包。
- **恢复镜像失败**。脚本调用 OC4VM 内的 `macrecovery.exe`，使用[上游 Sequoia 对应的参数](https://github.com/DrDonk/recoveryOS/blob/84d1625/recoveryOS.go)，由该工具下载并根据 Apple 的 chunklist 校验镜像。检查是否可访问 Apple 恢复服务。Apple 提供的版本可能变化，如果恢复界面的版本不符合预期，请停止安装。
- **转换或引导失败**。确认 QEMU 支持 DMG，检查 VMware 版本与 VT-x 状态。参阅 [OC4VM 已知问题](https://github.com/DrDonk/OC4VM/wiki/Knowledge-Base)。无需预先关闭 Hyper-V 或内存完整性。

## 测试

将上游 ZIP 放到仓库根目录，在 PowerShell 中运行以下命令。

```powershell
.\tests\Test-Setup.ps1 -ZipPath .\oc4vm-3.0.1.zip
```

测试读取真实模板，模拟 Apple 下载、QEMU 和宿主检测，覆盖文件校验、磁盘比对失败、锁定状态、内存预警、恢复盘挂载、失败清理和重复运行。用 Bash 执行 `bash tests/test-smooth.sh` 可测试三档分辨率及工具报错处理。两组测试均不会启动 VMware，实际流畅度需要在目标电脑上验证。
