# ![Mac Blue Apple · Windows 11 · Intel x64](docs/assets/masthead.svg)

<p align="center">
  <strong>macOS 虚拟机启动器</strong> &nbsp;·&nbsp; v1.1.4
</p>

<p align="center">
  <a href="#快速开始">快速开始</a> &nbsp;·&nbsp;
  <a href="#终端与开发">终端</a> &nbsp;·&nbsp;
  <a href="#全屏与画质">画质</a> &nbsp;·&nbsp;
  <a href="#账号与软件">账号</a> &nbsp;·&nbsp;
  <a href="#常见问题">排错</a>
</p>

<table>
  <thead>
    <tr>
      <th width="50%" align="center">VMware 版</th>
      <th width="50%" align="center">GPU 试用版</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td align="center"><a href="docs/assets/vmware.png"><img src="docs/assets/vmware.png" alt="VMware 启动器，已选择全屏启动"></a></td>
      <td align="center"><a href="docs/assets/gpu.png"><img src="docs/assets/gpu.png" alt="GPU 启动器，含显示模式、虚拟机管理与联网入口"></a></td>
    </tr>
    <tr>
      <td align="center"><strong>Sequoia 15</strong><br>终端与日常开发</td>
      <td align="center"><strong>Tahoe 26.4</strong><br>Vulkan 加速</td>
    </tr>
    <tr>
      <td align="center"><a href="downloads/MacBlue-VMware.exe" title="下载 MacBlue-VMware.exe"><strong>下载 EXE</strong></a> · <a href="#快速开始">指南</a></td>
      <td align="center"><a href="downloads/MacBlue-GPU.exe" title="下载 MacBlue-GPU.exe"><strong>下载 EXE</strong></a> · <a href="GPU.md">指南</a></td>
    </tr>
  </tbody>
</table>

<p align="center">
  <a href="downloads/SHA256SUMS">SHA-256</a> &nbsp;·&nbsp;
  <a href="https://github.com/JoeJiang-927117/Mac-Blue-Apple/archive/refs/heads/main.zip">仓库 ZIP</a> &nbsp;·&nbsp;
  <a href="#脚本与配置">脚本</a> &nbsp;·&nbsp;
  <a href="#构建与测试">构建</a>
</p>

> 使用前请确认符合 [Apple 软件许可](https://www.apple.com/legal/sla/)。macOS 虚拟化仅限符合许可条件的 Apple 品牌硬件。非 Apple 硬件无法使用 Apple 半虚拟化 GPU。两版均无法保证 Apple 账号服务或原生 Mac 的图形性能。

## 快速开始

**已有 VMware 虚拟机**　如果系统装在本项目的默认位置，打开 `MacBlue-VMware.exe`，选「全屏启动」或「普通窗口」，点击「启动 macOS」。已开机时，在虚拟机窗口按 <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>Enter</kbd> 切换全屏。

**首次安装**　两版面向搭载 Intel 处理器的 Windows 11 x64 主机。要用 Terminal、写代码或运行 Agent，建议选 VMware 版。只需下载对应的 EXE，虚拟化软件、显卡驱动和 macOS 另行安装或下载。请一次只运行一台虚拟机。

<details>
<summary><strong>下载后如何核对 EXE？</strong></summary>

两个启动器都没有代码签名，Windows 可能提示未知发布者。请从可信来源下载，在 EXE 所在目录打开 Windows PowerShell，运行以下命令，逐项对照 [SHA-256 清单](downloads/SHA256SUMS)。

```powershell
Get-FileHash .\MacBlue-*.exe -Algorithm SHA256
```

如果结果不符，请停止运行并重新下载。也可以审阅源码后[自行构建](#构建与测试)。不同编译器生成的文件哈希可能不同。无需关闭安全软件。

</details>

### VMware 版 · 安装 Sequoia

1. **准备 Windows 主机。** 安装 [VMware Workstation Pro](https://knowledge.broadcom.com/external/article/368667/) 17.6 或更新版本，打开一次完成初始设置。按 <kbd>Ctrl</kbd> + <kbd>Shift</kbd> + <kbd>Esc</kbd>，在「性能 → CPU」确认虚拟化已启用。建议主机配备 16 GB 内存，目标分区至少留出 80 GiB。
2. **检查环境并启动。** 双击 `MacBlue-VMware.exe`，点「环境检查」查看主机、依赖和磁盘状态。检查通过后选择显示模式，点「启动 macOS」。留意 PowerShell 窗口里的安装提示和报错。
3. **准备恢复盘。** 首次创建需要 `qemu-img.exe`。缺少 QEMU 时，输入 `y` 可通过 WinGet 安装，Windows 可能要求管理员确认。也可手动安装 [QEMU for Windows](https://www.qemu.org/download/#windows)，使用默认目录或将程序加入 `PATH`。
4. **安装系统。** 若 VMware 询问新副本的来源，选「我已复制该虚拟机」。在 OpenCore 选择 **macOS Base System** 或等待自动引导。确认显示「重新安装 macOS Sequoia」，选择 **Macintosh HD**。模板盘已分区，**无需抹盘**。保持联网，等待多次自动重启。
5. **创建本地用户。** Apple 账号选「稍后设置」，取消使用 Apple 账号管理本地用户。进入桌面后正常关机，建议先拍摄快照，再安装 [VMware Tools](#全屏与画质)。

[准备恢复盘](https://github.com/DrDonk/OC4VM/wiki/Before-Installation) · [安装系统](https://github.com/DrDonk/OC4VM/wiki/Installing-macOS) · [安装后设置](https://github.com/DrDonk/OC4VM/wiki/After-Installation)

### GPU 试用版 · 安装 Tahoe 26.4

GPU 版通过第三方 reims-vgpu Beta 新建 `mba-tahoe-26-4`，与原 VMware 虚拟机分开。请先阅读 **[GPU 安装与画质指南](GPU.md)**，只用测试数据。该版本缺少后续安全更新。

- **安装前**确认 Windows Hypervisor Platform 已启用，显卡驱动支持 Vulkan。若 Apple 目录已下架 26.4，且手头没有可信的离线镜像，安装会停止。
- **安装时**主机需联网下载组件，虚拟机暂时断网。请按指南核对新虚拟盘及安装介质，再选择对应的离线安装步骤。
- **进入桌面后**运行 `sw_vers`，核对版本 `26.4` 和构建号 `25E246`。正常关机，在启动器点「完成安装并联网」，输入 `y` 确认弹出安装盘并恢复 NAT，再次开机。
- **应用异常回退时**可关机后尝试一次「兼容启动」。仅限已弹出安装盘的默认 GPU 配置，普通启动可恢复原有 CPU 行为。详见[适用条件与验证方法](GPU.md#兼容启动)。

**关闭启动器不会关闭虚拟机。** 两版都可拖动插画、蓝标或标题来移动窗口。右上角的圆形按钮用于最小化和关闭。结束使用时，请从 macOS 苹果菜单正常关机。

## 终端与开发

安装完成后，按 <kbd>⌘</kbd> + <kbd>空格</kbd> 搜索 **Terminal**，也可打开「应用程序 → 实用工具 → 终端」。这是 macOS 自带的 Terminal.app。恢复环境里的终端仅适合系统维护。

```bash
echo "$TERM_PROGRAM"
uname -m
sw_vers -productVersion
```

第一行通常显示 `Apple_Terminal`，第二行显示 Intel 架构 `x86_64`，第三行显示 macOS 版本。

**把工具复制到 Mac。** 在 Windows 启动器的「Terminal 与开发工具」旁点「打开目录」，把所需文件复制到虚拟机。下文的 `.command` 命令都在 **macOS 终端的工具目录**内执行。也可以输入 `/bin/bash` 和一个空格，拖入脚本后按回车。

<details>
<summary><strong>验证 Terminal 签名，检查 Git、Node.js 和 Codex</strong></summary>

```bash
/bin/bash Terminal.command
```

[Terminal.command](Terminal.command) 验证系统 Terminal.app 的 Apple 签名，列出 `ssh`、`git`、`node`、`npm` 和 `codex` 的命令路径，再进入主目录的交互式 zsh。它不会下载软件、改变默认 shell 或读取凭据。输入 `exit` 退出。

</details>

<details>
<summary><strong>安装开发者工具并运行 Codex CLI</strong></summary>

需要 Git 或编译器时，运行 `xcode-select --install`。按照 [Codex 快速入门](https://github.com/openai/codex#quickstart) 安装命令行工具。已有 Node.js 和 npm 时可以运行以下命令。

```bash
npm install -g @openai/codex
codex --version
```

也可从 [官方发布页](https://github.com/openai/codex/releases/latest) 获取 Intel Mac 版本 `codex-x86_64-apple-darwin.tar.gz`。进入可信的项目目录，运行 `codex`，按官方提示登录 ChatGPT。Terminal 和 Codex CLI 都不需要 Apple 账号。

Agent 默认在虚拟机内工作。要编辑 Windows 上的项目，可在 macOS 里克隆仓库，或只共享所需目录。尽量在虚拟磁盘内构建和测试。依赖嵌套虚拟化的容器和 GPU 工作负载需要单独验证。请勿分享含凭据的快照。

</details>

## 全屏与画质

| 操作 | VMware 版 | GPU 试用版 |
| --- | --- | --- |
| 全屏 | <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>Enter</kbd> 切换 | 关机后在启动器选择全屏模式 |
| 把控制权交还 Windows | <kbd>Ctrl</kbd> + <kbd>Alt</kbd> 释放键鼠 | <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>Win</kbd> 释放快捷键 |
| 显示设置 | VMware Tools 和「自动适应客户机」 | 先试 60 Hz，稳定后再[调整刷新率](GPU.md#管理和画质) |

### VMware 显示设置

完全关机并拍摄快照后再启动。在访达按 <kbd>⇧</kbd> + <kbd>⌘</kbd> + <kbd>G</kbd>，前往 `/Volumes/OPENCORE/OC4VM/iso/`。确认来源可信后打开 `darwin.iso`，安装 **VMware Tools** 并重启 macOS。GPU 试用版请跳过这些步骤和 `Smooth.command`。

- **看清代码和小字**　打开 VMware「查看 → 自动调整大小 → 自动适应客户机（Autofit Guest）」。进入全屏后在 macOS「系统设置 → 显示器」核对分辨率。若桌面仍有黑边，试试「立即适应客户机（Fit Guest Now）」。安装阶段出现黑边属常见现象。
- **让拖动和滚动更顺畅**　关闭 Autofit Guest，按屏幕比例选择较低的固定分辨率。全屏时拉伸客户机并保持宽高比。文字可能稍软，比例不同的屏幕可能仍有黑边。重新启用 Autofit Guest 即可恢复自适应。

<details>
<summary><strong>按屏幕比例选择固定分辨率</strong></summary>

| 画质 | 16∶9 | 16∶10 |
| --- | --- | --- |
| 低负载 | 1280×720 | 1280×800 |
| 均衡 | **1600×900** | **1600×1000** |
| 高清 | 1920×1080 | 1920×1200 |
| 超清 | 2560×1440 | 2560×1600 |

双击 [Smooth.command](Smooth.command)，按菜单选 `1` 到 `8`，直接回车选 1600×900，输入 `q` 取消。也可在终端指定尺寸，宽和高之间用小写 `x`。

```bash
/bin/bash Smooth.command 1600x900
```

1600×900 比 1920×1080 每帧少约 31% 的像素。脚本通过 VMware Tools 设置并检查实际分辨率，无需管理员权限。重启后可能需要重新设置。若未生效，可在 macOS「显示器」里选择可用尺寸。

</details>

<details>
<summary><strong>降低内存和动画负载，比较调整前后的流畅度</strong></summary>

- **Windows**　接通电源，优先使用 SSD，关闭暂时不用的大型应用。启动 8 GiB 的虚拟机前，建议让主机有约 10 GiB 可用内存。旧虚拟机可在关机后按 [OC4VM 建议](https://github.com/DrDonk/OC4VM/wiki/CPUs-and-Cores)，将处理器设为 2 个、每个 2 核。
- **macOS**　在「系统设置 → 辅助功能 → 显示」打开「减弱动态效果」和「降低透明度」，使用静态壁纸，在「桌面与程序坞」把最小化效果改成「缩放」。这些调整可以随时撤销，无法补足 Metal 加速。
- **对比测试**　等首次索引结束，在虚拟机内用浏览器打开本地 [FrameTest.html](FrameTest.html)。固定浏览器、缩放比例和窗口大小，每种分辨率各测三轮。页面预热 1 秒，采样 10 秒。P95 间隔越低、超过 50 ms 的次数越少，通常越平稳。数据只保留在当前页面。
- **实际体验**　连续滚动同一网页、拖动访达窗口并切换应用。使用 30 分钟后做两次正常关机和开机，检查是否卡死、异常重启或出现磁盘错误。若磁盘长时间满载且可用内存低，先关闭宿主应用。若只在高分辨率下卡顿，先降分辨率。

浏览器测到的是动画回调间隔，受刷新率、节能策略和前台状态影响。它无法测出显示器的实际帧率。

</details>

## 账号与软件

**下载应用**　VMware 默认使用 NAT。GPU 版安装完需先「完成安装并联网」。联网后可用 Safari 从开发者官网下载支持 Intel Mac 的软件。仅支持 Apple 芯片的应用无法在此运行。

**Apple 账号**　[OC4VM 安装指南](https://github.com/DrDonk/OC4VM/wiki/Installing-macOS) 要求跳过 Apple 账号，VMware 版请使用本地用户。GPU 试用版也尚未验证系统登录。如需 iCloud、App Store 或 iMessage，请使用受支持的 Mac。

<details>
<summary><strong>在 macOS 内打开登录设置</strong></summary>

在受支持的 Mac 上，打开「苹果菜单 → 系统设置」，点边栏顶部的「登录 Apple 账号」。也可在启动器点「登录说明 → 打开工具目录」，复制 [AppleAccount.command](AppleAccount.command) 到 Mac 后运行 `/bin/bash AppleAccount.command`。

脚本只请求打开 Apple 系统设置。如果只看到设置主页，请手动选择登录入口。它不更改设备身份、不接收凭据，也无法保证 Apple 接受登录请求。**请勿在 Windows 启动器或终端输入 Apple 账号密码和验证码。** 参阅 [Apple 登录说明](https://support.apple.com/zh-cn/111001)。

</details>

<details>
<summary><strong>下载失败时检查网络和系统时间</strong></summary>

```bash
/bin/bash AppleAccount.command --check
```

检查会显示系统版本、构建号、架构和 UTC 时间，只访问两个 Apple 公开网页，不提交账号信息或保留下载文件。检查通过也无法验证 App Store 或系统登录。

脚本会忽略已标明缓存时长大于零的响应。网页时间缺失、两次估计相差超过 30 秒时，会提示「时间检查不确定」。估计时差超过 60 秒时，运行 `/bin/bash AppleAccount.command --time`，在「系统设置 → 通用 → 日期与时间」中启用自动设置，再次检查。

网页缓存和网络延迟都会影响估计结果。如果仍持续走慢，请核对 Windows 主机的时间同步和虚拟化后端。工具不会自行修改时间或引导配置。

</details>

<details>
<summary><strong>检查输入法、剪贴板、声音和外设</strong></summary>

- **键盘**　在「系统设置 → 键盘 → 文本输入」添加拼音，在备忘录试用输入法和复制粘贴。VMware 捕获键盘后，Windows 键通常对应 Command，Alt 对应 Option，可在「键盘快捷键 → 修饰键」确认。
- **文件**　安装 VMware Tools 后，在「选项 → 客户机隔离」检查是否允许复制粘贴，先用无敏感内容的文本测试。已有可信 SMB 共享时，可在访达按 <kbd>⌘</kbd> + <kbd>K</kbd> 连接。
- **声音**　在「系统设置 → 声音 → 输出」选择可用设备，播放带人声的视频检查同步和音量。
- **应用和 USB**　试用打开、保存和重启后读回。USB 设备一次交给一个系统，切换前先安全弹出移动存储。

两版都无法保证隔空投送、接力或受保护视频可用。重要文件请另行备份。

</details>

## 脚本与配置

[下载完整仓库](https://github.com/JoeJiang-927117/Mac-Blue-Apple/archive/refs/heads/main.zip) 后解压整个文件夹，保留 `.cmd` 和对应的 `.ps1` 在同一目录。脚本本身无需以管理员身份启动。

| Windows 入口 | 用途 |
| --- | --- |
| [Start.cmd](Start.cmd) | 用 [OC4VM 3.0.1](https://github.com/DrDonk/OC4VM/releases/tag/3.0.1) 和 VMware 全屏启动 Sequoia，首次创建会准备恢复盘 |
| [Windowed.cmd](Windowed.cmd) | 在普通窗口打开同一台 VMware 虚拟机 |
| [TryGPU.cmd](TryGPU.cmd) | 使用 QEMU 和 reims-vgpu 独立试用 Tahoe 26.4，先阅读 [GPU 指南](GPU.md) |

<details>
<summary><strong>默认文件位置和 VMware 配置</strong></summary>

两个 EXE 都内置启动脚本、指南和工具。默认文件位置如下。

- VMware 配置　`%USERPROFILE%\Virtual Machines\Mac-Blue-Apple\macos.vmx`
- 工具目录　`%LOCALAPPDATA%\Mac-Blue-Apple\Tools`
- GPU 版数据　`%LOCALAPPDATA%\Mac-Blue-Apple\Reims`

| VMware 配置 | 默认值 |
| --- | --- |
| 处理器 | 2 个处理器，每个 2 核，共 4 vCPU |
| 内存 | 8192 MiB |
| 网络 | NAT |
| 系统盘 | SATA 0:0，500 GiB 稀疏磁盘，随写入增长 |
| 恢复盘 | SATA 0:2，`sequoia.vmdk` |

虚拟磁盘上限可能大于主机可用空间，快照也会占用磁盘。请留意 Windows 分区剩余空间。启动器每次把内置脚本写入新的本地目录，脚本结束后尝试清理。脚本不更改 Windows 安全设置，不修改 VMware 程序，不格式化物理磁盘。

</details>

<details>
<summary><strong>检查现有配置，或在其他盘创建虚拟机</strong></summary>

[Setup.ps1](Setup.ps1) 创建时用 QEMU 比对恢复盘与原镜像的内容。再次运行会检查锁、磁盘文件和主机资源，跳过下载，不重写已有配置。安装完成后按上游说明移除恢复盘，仍可打开原虚拟机。

在源码目录内打开 Windows PowerShell。`-CheckOnly` 仅检查环境，`-NoLaunch` 准备或检查配置后不开机。全屏使用 VMware 的 `-X` 参数，`-Windowed` 改为普通窗口。显示模式只影响本次启动，不更改 VMware 全局偏好。

若目标目录已存在却没有 `macos.vmx`，脚本会停止。要创建第二台虚拟机，请指定一个**尚不存在**的目录。以下示例创建后不开机。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Setup.ps1 -VMDirectory 'D:\VMs\Sequoia' -NoLaunch
```

GPU 版的检查、联网和管理参数见 [TryGPU.ps1](TryGPU.ps1) 和 [GPU 管理说明](GPU.md#管理和画质)。

</details>

## 常见问题

<details>
<summary><strong>VMware 提示虚拟机已锁定</strong></summary>

先检查虚拟机是否已经开机。如果正在运行，回到原窗口使用即可。请勿手动删除锁文件。若自定义过 VMware 热键，请用对应的按键切换全屏。

</details>

<details>
<summary><strong>Windows 提示脚本未签名</strong></summary>

确认 ZIP 来自本仓库并审阅脚本后，可在 ZIP 文件属性中勾选「解除锁定」再重新解压。若组织策略禁止运行，请联系管理员。启动器只为当前 PowerShell 进程指定 `RemoteSigned`。

</details>

<details>
<summary><strong>GitHub 下载慢或 OC4VM 校验失败</strong></summary>

手动下载 [oc4vm-3.0.1.zip](https://github.com/DrDonk/OC4VM/releases/download/3.0.1/oc4vm-3.0.1.zip)（约 265 MiB），保留压缩包原样，放在 EXE 或 `Start.cmd` 旁重试。脚本对本地和在线包都校验[上游 SHA-512](https://github.com/DrDonk/OC4VM/releases/download/3.0.1/oc4vm-3.0.1.sha512)。校验失败请重新获取原包。

</details>

<details>
<summary><strong>恢复镜像下载、转换或引导失败</strong></summary>

脚本调用 OC4VM 的 `macrecovery.exe`，使用 [Sequoia 对应参数](https://github.com/DrDonk/recoveryOS/blob/84d1625/recoveryOS.go) 下载镜像，并根据 Apple 的 chunklist 校验。先检查是否能访问 Apple 恢复服务。若恢复界面显示的版本不符合预期，请停止安装。

转换失败请确认 QEMU 支持 DMG。引导失败请检查 VMware 版本与 VT-x 状态，参阅 [OC4VM 已知问题](https://github.com/DrDonk/OC4VM/wiki/Knowledge-Base)。无需预先关闭 Hyper-V 或内存完整性。

</details>

## 构建与测试

在 Windows 11 x64 的源码目录打开 Windows PowerShell。运行 [`.\Build.ps1`](Build.ps1) 会调用系统 .NET Framework C# 编译器，在 `downloads` 生成两个 EXE 和 SHA-256 清单。

<details>
<summary><strong>测试启动器、VMware 模板和 GPU 脚本</strong></summary>

将 OC4VM 原版 ZIP 放在仓库根目录，然后执行以下命令。

```powershell
.\Build.ps1 -Test -OutputDirectory .\build
.\tests\Test-Setup.ps1 -ZipPath .\oc4vm-3.0.1.zip
.\tests\Test-GPU.ps1
```

- [启动器测试](tests/Test-Launcher.cs) 打开界面、保存预览图，测试最小化、还原和关闭，核对内置文件与启动参数组合。
- [VMware 测试](tests/Test-Setup.ps1) 读取真实模板，模拟 Apple 下载、QEMU、VMware 启动和主机检测。覆盖全屏与窗口参数、校验失败、磁盘比对、锁定、内存预警、恢复盘挂载、清理和重复运行。
- [GPU 测试](tests/Test-GPU.ps1) 模拟 Windows 主机与 `reims-ctl` 的状态变化。传入 `-ZipPath` 指向上游发布包，可额外测试校验、解压和损坏检测。

</details>

<details>
<summary><strong>在 Linux 上测试工具脚本和启动器</strong></summary>

```bash
bash tests/test-account.sh
bash tests/test-smooth.sh
```

两项测试分别模拟网络响应、超时和异常，以及八种分辨率和工具报错。若要测试启动器，需准备 Mono、WinForms、libgdiplus 和运行窗口管理器的图形环境，在 PowerShell 7 的构建命令中加入 `-MonoCompiler /path/to/mcs.exe`。

</details>

这些测试不会启动虚拟机。实际帧率、稳定性和应用兼容性仍需在目标电脑上验证。

<p align="center"><a href="#快速开始">返回快速开始 ↑</a> &nbsp;·&nbsp; <a href="GPU.md">GPU 试用指南</a></p>
