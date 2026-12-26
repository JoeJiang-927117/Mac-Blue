# ![Mac Blue Apple · Windows 11 · Intel x64](docs/assets/masthead.svg)

<p align="center">
  <strong>macOS 虚拟机启动器</strong> &nbsp;·&nbsp; 独立版 2.2.0（Tahoe 26.7.5 实机验证） &nbsp;·&nbsp; VMware 版 2.1.0
</p>

<p align="center">
  <a href="#实机演示与截图">实机演示</a> &nbsp;·&nbsp;
  <a href="#快速开始">快速开始</a> &nbsp;·&nbsp;
  <a href="#全屏与画质">画质与避坑</a> &nbsp;·&nbsp;
  <a href="#脚本与配置">自定义盘符脚本</a> &nbsp;·&nbsp;
  <a href="#终端与开发">终端</a> &nbsp;·&nbsp;
  <a href="#账号与软件">账号</a> &nbsp;·&nbsp;
  <a href="#常见问题">排错</a>
</p>

<table>
  <thead>
    <tr>
      <th width="50%" align="center">独立版</th>
      <th width="50%" align="center">VMware 版</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td align="center"><a href="docs/assets/standalone.png"><img src="docs/assets/standalone.png" alt="独立版，含系统来源、显示模式、显卡选择与启动入口"></a></td>
      <td align="center"><a href="docs/assets/vmware.png"><img src="docs/assets/vmware.png" alt="VMware 启动器，已选择全屏启动"></a></td>
    </tr>
    <tr>
      <td align="center"><strong>Tahoe 26.7.5</strong><br>Vulkan / Metal 硬件加速（已实机验证）</td>
      <td align="center"><strong>Sequoia 15</strong><br>终端与日常开发</td>
    </tr>
    <tr>
      <td align="center"><a href="downloads/MacBlue.exe" title="下载 MacBlue.exe"><strong>下载整合 EXE (89.5 MB)</strong></a> · <a href="Standalone.md">完整教程</a> · <a href="Tahoe.cmd">自定义盘符脚本</a></td>
      <td align="center"><a href="downloads/MacBlue-VMware.exe" title="下载 MacBlue-VMware.exe"><strong>下载 EXE</strong></a> · <a href="#vmware-版--安装-sequoia">指南</a></td>
    </tr>
  </tbody>
</table>

<p align="center">
  <a href="https://github.com/JoeJiang-927117/Mac-Blue-Apple/releases/latest">Releases 下载页</a> &nbsp;·&nbsp;
  <a href="downloads/SHA256SUMS">SHA-256</a> &nbsp;·&nbsp;
  <a href="https://github.com/JoeJiang-927117/Mac-Blue-Apple/archive/refs/heads/main.zip">仓库 ZIP</a> &nbsp;·&nbsp;
  <a href="#脚本与配置">脚本</a> &nbsp;·&nbsp;
  <a href="#构建与测试">构建</a>
</p>

> 使用前请确认符合 [Apple 软件许可](https://www.apple.com/legal/sla/)。macOS 虚拟化仅限符合许可条件的 Apple 品牌硬件。非 Apple 硬件无法使用 Apple 半虚拟化 GPU。两版均无法保证 Apple 账号服务或原生 Mac 的图形性能。

## 实机演示与截图

> **实测主机**：华硕天选 6 Pro（`FX608JMR`，Intel Core i7-14650HX + **NVIDIA GeForce RTX 5060 Laptop GPU** + 16 GB RAM，Windows 11 x64，BIOS/奥创中心开启**独显直连**）  
> **实测系统**：**macOS Tahoe 26.7.5**（`25G450`），6 vCPU / 8 GB RAM / 128 GB 动态盘（置于 `E:\Virtual Machines\tahoe`，少占 C 盘），**120 Hz 无边框全屏**，`reims-vgpu` Vulkan 硬件加速。

### 实录演示视频

- **[点击下载 / 观看实机录屏 `tahoe-demo.mp4`（6.18 MB）](docs/assets/tahoe-demo.mp4)**（或见 [GitHub Release 页面](https://github.com/JoeJiang-927117/Mac-Blue-Apple/releases/latest) 在线播放）

### 无损高清实机截图（点击查看大图）

<p align="center">
  <a href="docs/assets/tahoe-about-rtx5060.png"><img src="docs/assets/tahoe-about-rtx5060.png" alt="关于本机：macOS Tahoe 26.7.5 + GeForce RTX 5060 Laptop GPU 7.7 GB" width="100%"></a>
</p>

<table>
  <tbody>
    <tr>
      <td width="50%" align="center">
        <a href="docs/assets/tahoe-desktop.png"><img src="docs/assets/tahoe-desktop.png" alt="macOS Tahoe 26.7.5 桌面与液态玻璃程序坞"></a><br>
        <sub>桌面小组件与液态玻璃 Dock（Retina HiDPI）</sub>
      </td>
      <td width="50%" align="center">
        <a href="docs/assets/tahoe-settings.png"><img src="docs/assets/tahoe-settings.png" alt="macOS Tahoe 26.7.5 系统设置"></a><br>
        <sub>系统设置与硬件加速界面</sub>
      </td>
    </tr>
    <tr>
      <td width="50%" align="center">
        <a href="docs/assets/tahoe-safari.png"><img src="docs/assets/tahoe-safari.png" alt="Safari 浏览器实机运行"></a><br>
        <sub>Safari 浏览器与虚拟以太网联网</sub>
      </td>
      <td width="50%" align="center">
        <a href="docs/assets/tahoe-appstore.png"><img src="docs/assets/tahoe-appstore.png" alt="App Store 探索页"></a><br>
        <sub>App Store 与应用渲染</sub>
      </td>
    </tr>
  </tbody>
</table>

## 快速开始

**独立版（推荐 · Tahoe 26.7.5 + Vulkan 硬件加速）**　Windows 11 x64 直接使用单文件整合包 **[MacBlue.exe](downloads/MacBlue.exe)**（约 89.5 MB，已内置 `reims-vgpu 2026-12-22`、`QEMU 11.1.90`、`reims-ctl`、`reims-util`、`OpenCore 1.0.8` 与 `OVMF` 固件），无需安装 VMware 或全局 QEMU。如果想把虚拟盘放在 **D 盘 / E 盘（不占 C 盘）** 并自动生成桌面快捷方式，可直接用仓库自带的 **[Tahoe.cmd](Tahoe.cmd) / [Tahoe-Setup.ps1](Tahoe-Setup.ps1)**。

1. **宿主机准备（仅需 2 项）**：
   - 在 Windows「启用或关闭 Windows 功能」中勾选 **「Windows 虚拟机监控程序平台」（Windows Hypervisor Platform / WHPX）**，并确认 BIOS 虚拟化已开启。
   - 安装显卡厂商最新 **Vulkan 驱动**。**双显卡游戏本（如天选 / 拯救者）强烈建议在奥创中心等控制软件切到「独显直连（Ultimate）」并重启 Windows**，可消除跨 PCIe 拷帧导致的鼠标卡顿。
   - 建议主机至少 16 GB 内存，目标分区预留 **60–80 GiB** 空间（装完系统初始约占 35 GB）。
2. **创建并安装 Tahoe 26.7.5**：
   - **图形界面一键装**：双击 `MacBlue.exe` → 点「环境检查」→ 选择 **「Tahoe 当前版」** 和「智能全屏」→ 点「启动 macOS」。
   - **自定义非 C 盘（如 E 盘）一键装**：解压仓库，双击 [Tahoe.cmd](Tahoe.cmd) 或在 PowerShell 运行：
     ```powershell
     .\Tahoe-Setup.ps1 -VMDir "E:\Virtual Machines\tahoe" -Cpus 6 -Memory 8G -Gpu 1 -CreateDesktopShortcut
     ```
   - 首次启动进入 macOS 恢复界面后，按 [新盘初始化步骤](Standalone.md#安装与再次启动) 将空白 `QEMU NVMe Ctrl Media` 抹成 APFS（名称 `Macintosh HD`），点 **「重新安装 macOS Tahoe」** 联网等待完成（约需下载 17 GB，剩余时间开头常虚报数小时属正常现象）。
3. **首次进桌面后的 4 个必做设置（实机经验总结）**：
   - **解决开机锁屏双鼠标点不动**：macOS Tahoe 默认开启 FileVault，预启动解锁屏尚未加载显卡驱动，直接点一下窗口标题栏并**用键盘盲打密码回车**进桌面；进桌面后立刻打开 **「系统设置 → 隐私与安全性 → 文件保险箱（FileVault）」关闭**，并在 **「用户与群组 → 自动登录」选择你的账号**，此后开机直进桌面。
   - **调大图标与锐利画质**：打开 **「系统设置 → 显示器」**，选 **「较大文字」** 或 **`1280×800 / 1440×900`（HiDPI）**；**颜色描述文件**改为 **`sRGB IEC61966-2.1`**，并在 **「辅助功能 → 显示」开启「增强对比度」**，可解决液态玻璃明暗发灰混色问题。
   - **更换静态壁纸**：打开 **「系统设置 → 壁纸」**，换用静态高清壁纸，避开 4K 航拍视频与默认 Lake Tahoe 动态壁纸的已知 Vulkan 转译异常。
   - **完成收尾并切纯无边框全屏**：从苹果菜单正常关机，图形版点「完成安装」；脚本版运行 `.\Tahoe.cmd -Action Finish`（自动弹出安装盘、删除 2.7 GB 残留 `installer.img`、切 120 Hz 无边框全屏并创建桌面快捷方式 `macOS Tahoe.lnk`）。全屏下按 **`Ctrl + Alt + Win`** 再按 `Alt + Tab` 即可切回 Windows。

<details>
<summary><strong>为什么直接选「Tahoe 当前版（26.7.5）」而不是 26.4？</strong></summary>

2026 年 12 月 26 日实测，Apple 官方软件更新目录与 CDN 已停供 `macOS Tahoe 26.4`（产品编号 `122-10756`，CDN 返回 `HTTP 403`）。而 `reims-vgpu` 驱动要求 **macOS 26.4 或更高版本**，因此直接选择 **「Tahoe 当前版」** 联网恢复即可安装当前官方最新稳定版 **Tahoe 26.7.5（`25G450`）**，同样完整支持 RTX 5060 等显卡的 Vulkan/Metal 硬件加速，且包含全部最新安全更新。

</details>

<details>
<summary><strong>虚拟机联网与外网代理怎么配？（Wi-Fi 显示灰色但其实已联网）</strong></summary>

- 虚拟机使用 **虚拟有线网卡（以太网 NAT）**，菜单栏 Wi-Fi 图标显示灰色属正常现象，国内网站（Safari / 微信等）可直接联网使用。
- 若 Windows 宿主机开着普通 HTTP 代理（如 `127.0.0.1:7897`），QEMU 默认不走宿主系统代理。想让 macOS 也走宿主机代理访问外网，任选一种：
  1. **推荐**：在 Windows 代理软件中开启 **「允许局域网连接（Allow LAN）」**；在 macOS 打开 **「系统设置 → 网络 → 以太网 → 详细信息 → 代理」**，勾选 HTTP 和 HTTPS 代理，服务器填 **`10.0.2.2`**（QEMU 固定指向 Windows 宿主机的网关），端口填宿主机代理端口（如 `7897`）。
  2. **或直接在宿主机代理软件开启 TUN 模式**，macOS 内无需任何配置即可自动接管流量。

</details>

**已有 Sequoia**　独立版新建 Tahoe 虚拟机，不能直接加速 Sequoia。要继续使用原系统，保留 VMware，打开 `MacBlue-VMware.exe`。在虚拟机窗口按 <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>Enter</kbd> 切换全屏。请一次只开一台虚拟机。

<details>
<summary><strong>下载后如何核对 EXE？</strong></summary>

两个启动器都没有代码签名，Windows 可能提示未知发布者。请从可信来源下载，在 EXE 所在目录打开 Windows PowerShell，运行以下命令，逐项对照 [SHA-256 清单](downloads/SHA256SUMS)。

```powershell
Get-FileHash .\MacBlue*.exe -Algorithm SHA256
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

**关闭启动器不会关闭虚拟机。** 两版都可拖动插画、蓝标或标题来移动窗口。右上角的圆形按钮用于最小化和关闭。结束使用时，请从 macOS 苹果菜单正常关机。

## 终端与开发

安装完成后，按 <kbd>⌘</kbd> + <kbd>空格</kbd> 搜索 **Terminal**，也可打开「应用程序 → 实用工具 → 终端」。这是 macOS 自带的 Terminal.app。恢复环境里的终端仅适合系统维护。

```bash
echo "$TERM_PROGRAM"
uname -m
sw_vers -productVersion
```

第一行通常显示 `Apple_Terminal`，第二行显示 Intel 架构 `x86_64`，第三行显示 macOS 版本。

**把工具复制到 Mac。** 在独立版点击「开发工具」，或在 VMware 版的「Terminal 与开发工具」旁点「打开目录」，把所需文件复制到虚拟机。下文的 `.command` 命令都在 **macOS 终端的工具目录**内执行。也可以输入 `/bin/bash` 和一个空格，拖入脚本后按回车。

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

| 操作 | VMware 版 | 独立版 |
| --- | --- | --- |
| 全屏 | <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>Enter</kbd> 切换 | 关机后在启动器选择全屏模式 |
| 把控制权交还 Windows | <kbd>Ctrl</kbd> + <kbd>Alt</kbd> 释放键鼠 | <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>Win</kbd> 释放快捷键 |
| 显示设置 | VMware Tools 和「自动适应客户机」 | 先试 60 Hz，稳定后再[调整刷新率](Standalone.md#全屏与画质) |

### VMware 显示设置

**已经进入 Sequoia 桌面，滚动或切换窗口时卡顿？** 打开 [VMware 版 2.1](downloads/MacBlue-VMware.exe) 的「画质与流畅度」。可以在虚拟机运行时使用，无需再点「启动 macOS」。下列步骤需要 VMware Tools，安装方法见下方。

1. 将启动器拖到虚拟机所在的显示器，确认 Windows 使用推荐分辨率。启动器读取当前输出像素，读取失败时显示估算值。多屏环境下，换屏后请重新打开此页。
2. 在 VMware「查看 → 自动调整大小」里取消「自动适应客户机」。先选 **均衡**，点击「复制终端命令」。在 Mac 的「应用程序 → 实用工具 → 终端」选「编辑 → 粘贴」并回车。核对输出中的 `Effective resolution` 与所选尺寸是否一致。若不一致，试另一档，或重新启用自动适应。
3. 默认勾选「同时打开辅助功能」。在 Mac「辅助功能 → 显示」中试开「减弱动态效果」，比较切换窗口的体感。只想改分辨率时先取消勾选。若设置没有自动打开，可从苹果菜单进入系统设置。**命令只调用 VMware Tools 和可选的系统设置入口**，不自动改动画、透明度、Dock 动效或虚拟机配置。
4. **恢复**　在 VMware 重新启用「自动适应客户机」，再点「立即适应客户机」。在 macOS 把手动调整的「减弱动态效果」复原即可。

| 档位 | Windows 输出为 2560×1600 时 | 相对原尺寸的每帧像素量 |
| --- | --- | --- |
| 清晰 | 2560×1600，适合终端小字 | 100% |
| 均衡 | 1920×1200，先用这档比较滚动 | 约 56% |
| 轻量 | 1600×1000，优先减轻绘制负担 | 约 39% |

实际档位按屏幕比例取整，小屏可能只显示一两档。像素数无法直接换算成帧率。**清晰度优先**时用原大小窗口或「清晰」全屏，关闭拉伸。降低分辨率后想铺满屏幕，可选择等比拉伸，小字可能变软。全屏上下有黑边时，取消固定 VMware 顶部工具栏，把鼠标移开。

<details>
<summary><strong>安装 VMware Tools，保留透明效果与神灯动画</strong></summary>

若已能自动调整分辨率，通常无需重装。首次安装前请正常关机并拍摄快照。启动后在访达「前往 → 前往文件夹」输入 `/Volumes/OPENCORE/OC4VM/iso/`。确认来源可信后打开 `darwin.iso`，安装 **VMware Tools** 并重启 macOS。若找不到该卷，可把可信的 `darwin.iso` 接入 VMware 的 CD/DVD，在访达「前往 → 电脑」打开 VMware Tools。独立版请跳过这些步骤和 `Smooth.command`。

在「辅助功能 → 显示」关闭「增强对比度」和「降低透明度」可恢复系统半透明效果。若要尝试神灯动画，关闭「减弱动态效果」，在「桌面与程序坞」选择「神奇效果」。VMware Tools 不提供 Metal 加速，部分效果可能仍不可用。

</details>

<details>
<summary><strong>按屏幕比例选择固定分辨率</strong></summary>

| 画质 | 16∶9 | 16∶10 |
| --- | --- | --- |
| 低负载 | 1280×720 | 1280×800 |
| 均衡 | **1600×900** | **1600×1000** |
| 高清 | 1920×1080 | 1920×1200 |
| 超清 | 2560×1440 | 2560×1600 |

如果无法跨系统粘贴，把 [Smooth.command](Smooth.command) 复制到 Mac，在终端运行 `/bin/bash Smooth.command`。按菜单选 `1` 到 `8`，另有 `9` 和 `10` 对应 1440×810 和 1440×900。输入 `m` 仅打开辅助功能，直接回车或输入 `q` 取消。也可在终端指定尺寸，宽和高之间用小写 `x`。

```bash
/bin/bash Smooth.command 1600x900
```

1600×900 比 1920×1080 每帧少约 31% 的像素。脚本通过 VMware Tools 设置并检查实际分辨率，无需管理员权限。重启后可能需要重新设置。若未生效，可在 macOS「显示器」里选择可用尺寸。

</details>

<details>
<summary><strong>降低内存和动画负载，比较调整前后的流畅度</strong></summary>

- **Windows**　接通电源，优先使用 SSD，关闭暂时不用的大型应用。启动 8 GiB 的虚拟机前，建议让主机有约 10 GiB 可用内存。旧虚拟机可在关机后按 [OC4VM 建议](https://github.com/DrDonk/OC4VM/wiki/CPUs-and-Cores)，将处理器设为 2 个、每个 2 核。
- **macOS**　试用静态壁纸，先只开「减弱动态效果」。如果愿意牺牲部分视觉效果，可再试「降低透明度」或把最小化改为「缩放」。每次只改一项。
- **对比测试**　等首次索引结束，在虚拟机内用浏览器打开 [FrameTest.html](FrameTest.html)。同一浏览器、100% 缩放，尽量保持窗口相同。清晰、均衡各测三轮，比较小字、细线、P95 间隔和超过 50 ms 的次数。预热 1 秒，采样 10 秒，数据只保留在当前页面。
- **手动滚动列表**　测试时在列表内用滚轮或触控板来回滚动。每帧取最早的滚轮事件，统计从浏览器事件时间戳到下一次动画回调的等待时间，至少采到 20 组才显示 P95。用相同手势对比，两项 P95 越低通常越好。自动模式只模拟页面里的窗口移动。
- **实际体验**　连续滚动同一网页、拖动访达窗口并切换应用。使用 30 分钟后做两次正常关机和开机，检查是否卡死、异常重启或出现磁盘错误。若磁盘长时间满载且可用内存低，先关闭宿主应用。若只在高分辨率下卡顿，先降分辨率。

浏览器结果受刷新率、节能策略和前台状态影响，无法测出实际屏幕帧率、系统窗口切换速度或从触控板到屏幕的完整延迟。

</details>

## 账号与软件

**下载应用**　VMware 默认使用 NAT。独立版安装完需在关机后点「完成安装」。联网后可用 Safari 从开发者官网下载支持 Intel Mac 的软件。仅支持 Apple 芯片的应用无法在此运行。

**Apple 账号**　[OC4VM 安装指南](https://github.com/DrDonk/OC4VM/wiki/Installing-macOS) 要求跳过 Apple 账号，VMware 版请使用本地用户。独立版也尚未验证系统登录。如需 iCloud、App Store 或 iMessage，请使用受支持的 Mac。

<details>
<summary><strong>在 macOS 内打开登录设置</strong></summary>

在受支持的 Mac 上，打开「苹果菜单 → 系统设置」，点边栏顶部的「登录 Apple 账号」。也可在独立版点「开发工具」或在 VMware 版点「登录说明 → 打开工具目录」，复制 [AppleAccount.command](AppleAccount.command) 到 Mac 后运行 `/bin/bash AppleAccount.command`。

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
| [Tahoe.cmd](Tahoe.cmd) / [Tahoe-Setup.ps1](Tahoe-Setup.ps1) | 独立版 CLI 一键部署与管理：支持指定非 C 盘（如 E 盘）建机、自定义核数、一键弹盘清缓存、切 120/60 Hz 无边框全屏并创建桌面快捷方式 |
| [Start.cmd](Start.cmd) | 用 [OC4VM 3.0.1](https://github.com/DrDonk/OC4VM/releases/tag/3.0.1) 和 VMware 全屏启动 Sequoia，首次创建会准备恢复盘 |
| [Windowed.cmd](Windowed.cmd) | 在普通窗口打开同一台 VMware 虚拟机 |

<details>
<summary><strong>默认文件位置和 VMware 配置</strong></summary>

两个 EXE 都内置指南和工具。默认文件位置如下。

- VMware 配置　`%USERPROFILE%\Virtual Machines\Mac-Blue-Apple\macos.vmx`
- 工具目录　`%LOCALAPPDATA%\Mac-Blue-Apple\Tools`
- 独立版数据　`%LOCALAPPDATA%\Mac-Blue-Apple\Standalone`

| VMware 配置 | 默认值 |
| --- | --- |
| 处理器 | 2 个处理器，每个 2 核，共 4 vCPU |
| 内存 | 8192 MiB |
| 网络 | NAT |
| 系统盘 | SATA 0:0，500 GiB 稀疏磁盘，随写入增长 |
| 恢复盘 | SATA 0:2，`sequoia.vmdk` |

虚拟磁盘上限可能大于主机可用空间，快照也会占用磁盘。请留意 Windows 分区剩余空间。VMware 启动器每次把内置脚本写入新的本地目录，脚本结束后尝试清理。脚本不更改 Windows 安全设置，不修改 VMware 程序，不格式化物理磁盘。

</details>

<details>
<summary><strong>检查现有配置，或在其他盘创建虚拟机</strong></summary>

[Setup.ps1](Setup.ps1) 创建时用 QEMU 比对恢复盘与原镜像的内容。再次运行会检查锁、磁盘文件和主机资源，跳过下载，不重写已有配置。安装完成后按上游说明移除恢复盘，仍可打开原虚拟机。

在源码目录内打开 Windows PowerShell。`-CheckOnly` 仅检查环境，`-NoLaunch` 准备或检查配置后不开机。全屏使用 VMware 的 `-X` 参数，`-Windowed` 改为普通窗口。显示模式只影响本次启动，不更改 VMware 全局偏好。

若目标目录已存在却没有 `macos.vmx`，脚本会停止。要创建第二台虚拟机，请指定一个**尚不存在**的目录。以下示例创建后不开机。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Setup.ps1 -VMDirectory 'D:\VMs\Sequoia' -NoLaunch
```

独立版的运行记录、数据目录和联网步骤见[故障排查](Standalone.md#故障排查)。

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

只构建 VMware 版时可用 `.\Build.ps1 -VMwareOnly -Test -OutputDirectory .\build`，无需下载独立版组件。

所需的 Python、GNU binutils、固定版本依赖和源码地址见[独立版构建指南](Standalone.md#构建)。在项目根目录打开 Windows PowerShell。首次构建可按以下命令获取组件、生成两个 EXE，并执行测试。

```powershell
.\Build.ps1 -Fetch -Test -OutputDirectory .\build
```

- [独立版测试](tests/Test-Standalone.cs) 覆盖组件解压及损坏检测、四个安装来源、显卡和刷新率、状态检查、下载失败和联网重试。状态变化由测试模拟。
- [VMware 启动器测试](tests/Test-Launcher.cs) 核对图形界面、工具内容、屏幕适配命令和启动参数。将 OC4VM 原版 ZIP 放在仓库根目录可运行 `.\tests\Test-Setup.ps1 -ZipPath .\oc4vm-3.0.1.zip` 测试真实模板。
- 安装 Python Playwright 和 Chromium 后，运行 `python tests/test-frame.py` 检查页面统计、取消、尺寸变化和滚轮采样。
- Linux 构建可在 PowerShell 7 加 `-MonoCompiler /path/to/mcs.exe`，需要 Mono、WinForms、libgdiplus 和带窗口管理器的图形环境。`bash tests/test-account.sh` 和 `bash tests/test-smooth.sh` 分别测试网络诊断和分辨率脚本。

这些自动测试不会启动 macOS。实际显示效果、帧率和稳定性需在目标 Windows 电脑上验证。独立版另需 WHPX 和 Vulkan。

<p align="center"><a href="#快速开始">返回快速开始 ↑</a> &nbsp;·&nbsp; <a href="Standalone.md">独立版指南</a></p>
