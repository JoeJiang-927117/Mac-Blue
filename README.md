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

## 配置与文件

| 项目 | 默认值 |
| --- | --- |
| 虚拟机位置 | `%USERPROFILE%\Virtual Machines\Mac-Blue-Apple\macos.vmx` |
| 虚拟 CPU / 内存 | 4 vCPU / 8192 MB |
| 网络 | NAT |
| 系统盘 | SATA 0:0，模板自带 500 GiB 稀疏磁盘，随写入增长 |
| 恢复盘 | SATA 0:2，`sequoia.vmdk` |

磁盘上限可能大于 Windows 的可用空间。请监控宿主分区剩余空间，快照也会占用磁盘。脚本不更改 Windows 安全设置，不修改 VMware 程序，不格式化物理磁盘。

重复运行时，已有 `macos.vmx` 会直接交给 VMware 打开。目标目录存在但没有该文件时，脚本会停止。若想创建第二台虚拟机，请在解压目录的 PowerShell 中指定另一个尚不存在的目录。以下示例还会跳过自动打开 VMware。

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

测试读取真实模板，模拟 Apple 下载、QEMU 转换和宿主检测，覆盖文件校验、恢复盘挂载、失败清理和重复运行。测试不会启动 VMware，仍需在 Windows 主机上验证实际安装。
