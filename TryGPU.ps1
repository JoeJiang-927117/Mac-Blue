#requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('Start','Compat','Check','Eject','Manage')][string]$Action = 'Start',
    [ValidateSet('Keep','Native','Steady','High','Wide','Tall')][string]$DisplayMode = 'Keep',
    [switch]$FromLauncher
)

$ErrorActionPreference = 'Stop'
$version = '2026-12-22.6f5b0c8'
$package = "reims-vgpu-$version-windows-x86_64"
$zipHash = '97acb3bb49e17a51a483af4284364641e787863e3dfd049dc823bae6da77c2a3'
$vmName = 'mba-tahoe-26-4'
$packageDir = if ($FromLauncher -and $env:MBA_PACKAGE_DIR) { $env:MBA_PACKAGE_DIR } else { $PSScriptRoot }

function Assert-ReimsTools([string]$Directory) {
    # 固定版本的 Windows 发布包。首次解压前校验整包，再次启动时核对主要的可执行文件。
    $files = @{
        'bin/reims-ctl.exe' = '742edac74cfe8d36e072bfbeea300871b76e20726466b4b813236102e500e5c8'
        'bin/reims-util.exe' = '2063bb3fbcebaad1400198fab26f9a16c61b8c95bfc0c2d0d650bb13764b3ab3'
        'qemu/bin/qemu-system-x86_64.exe' = '4ab9132b3c6593d31e9b44b3a78a5c9d90e317e2c4b1f1ee2bffdc9a90e94c9e'
        'qemu/bin/qemu-img.exe' = '4fb4be41950af9e05023880a7beeb94b6cdefb23a58136ff1e1bf68b84b127d5'
    }
    foreach ($relative in $files.Keys) {
        $path = Join-Path $Directory $relative
        if (!(Test-Path -LiteralPath $path -PathType Leaf) -or (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $files[$relative]) {
            throw "程序缺失或校验不符：$path 。请关闭加速版后移走版本目录再试，保留 config 和 data 目录。"
        }
    }
}

function Install-ReimsPackage([string]$Root, [string]$Archive) {
    $destination = Join-Path $Root $package
    if (Test-Path -LiteralPath $destination) { throw "版本目录已存在，未覆盖：$destination" }
    $stage = Join-Path $Root ('.install-' + [guid]::NewGuid().ToString('N'))
    [void][IO.Directory]::CreateDirectory($stage)
    try {
        if (!(Test-Path -LiteralPath $Archive -PathType Leaf)) {
            $url = "https://github.com/steelbrain/reims-vgpu/releases/download/$version/$package.zip"
            $Archive = Join-Path $stage 'release.zip'
            $curl = Join-Path $env:SystemRoot 'System32\curl.exe'
            & $curl --fail --location --proto '=https' --connect-timeout 30 --retry 2 --output $Archive $url
            if ($LASTEXITCODE -ne 0) { throw "下载失败。可将 $package.zip 放到启动器同目录再试。" }
        }
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $stream = [IO.File]::OpenRead($Archive)
        try {
            if ((Get-FileHash -InputStream $stream -Algorithm SHA256).Hash -ne $zipHash) {
                throw '发布包 SHA-256 不符，已停止。'
            }
            [IO.Compression.ZipFile]::ExtractToDirectory($Archive, $stage)
        } finally { $stream.Dispose() }
        $unpacked = Join-Path $stage $package
        Assert-ReimsTools $unpacked
        [IO.Directory]::Move($unpacked, $destination)
    } finally {
        Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction Continue
    }
}

function Assert-ReimsDiagnostics([string[]]$Lines, [int]$Code) {
    # 预编译包没有源码安装记录，只有这个更新检查可以缺失。
    $checkout = '^FAIL checkout: no install record: reims-ctl update needs '
    if ($Lines -match '^FAIL hypervisor platform:') {
        throw '请在 Windows「启用或关闭 Windows 功能」中确认 Windows 虚拟机监控程序平台 (Windows Hypervisor Platform) 已开启，重启后再查。也请确认 BIOS 虚拟化已启用。'
    }
    if ($Lines -match '^FAIL vulkan:') { throw '未找到 Vulkan GPU。请检查显卡厂商驱动。' }
    $errors = @($Lines -match '^FAIL ' -notmatch $checkout)
    if ($errors.Count -or ($Code -ne 0 -and !($Code -eq 1 -and ($Lines -match $checkout)))) {
        throw "加速版自检未通过（退出码 $Code）。请检查上面的 FAIL 项。"
    }
    foreach ($key in 'host','qemu','vulkan','reims-util','hypervisor platform') {
        if (!($Lines -match "^ok\s+$key\:\s")) { throw "缺少 $key 的检测结果，已停止。" }
    }
    if ($Lines -match $checkout) { Write-Host '预编译版没有源码更新记录，checkout 提示仅涉及源码更新。' }
}

function Get-DisplayOptions([string]$Mode) {
    # 无边框模式由显示器决定尺寸。窗口大小以桌面逻辑单位表示。
    switch ($Mode) {
        'Keep'   { @('--borderless','true','--refresh-rate','auto') }
        'Native' { @('--borderless','true','--refresh-rate','auto') }
        'Steady' { @('--borderless','true','--refresh-rate','60') }
        'High'   { @('--borderless','true','--refresh-rate','120') }
        'Wide'   { @('--borderless','false','--refresh-rate','60','--resolution','1600x900') }
        'Tall'   { @('--borderless','false','--refresh-rate','60','--resolution','1600x1000') }
        default  { throw '未知显示模式。' }
    }
}

function Show-GpuResources([bool]$NewVM) {
    $drive = [IO.DriveInfo]::new([IO.Path]::GetPathRoot($env:LOCALAPPDATA))
    $free = [long](Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory * 1KB
    Write-Host ('Windows 可用内存 {0:N1} GiB，目标盘可用 {1:N1} GiB。' -f ($free / 1GB), ($drive.AvailableFreeSpace / 1GB))
    if ($drive.AvailableFreeSpace -lt 5GB -or ($NewVM -and $drive.AvailableFreeSpace -lt 60GB)) {
        throw '目标盘空间过低。新装系统建议至少预留 80 GiB。'
    }
    if ($NewVM -and $drive.AvailableFreeSpace -lt 80GB) { Write-Warning '建议为安装和更新留出 80 GiB 空间。' }
    if ($free -lt 10GB) { Write-Warning '默认虚拟机占用 8 GiB。请关闭其他虚拟机及占用内存较大的应用。' }
}

function Get-InstallerOptions([string]$Directory) {
    # Allow a previously prepared raw installer. Never execute a sidecar without explicit consent.
    foreach ($kind in 'offline-installer','createinstallmedia') {
        $image = Join-Path $Directory "macOS-Tahoe-26.4-25E246-$kind.img"
        if (!(Test-Path -LiteralPath $image -PathType Leaf)) { continue }
        Write-Host "发现本地安装镜像：$image"
        Write-Warning '文件名不能验证系统版本或来源。仅使用你自己从 Apple 原版 26.4 (25E246) 制作的完整镜像。'
        if ((Read-Host '确认来源并使用此镜像？输入 y 使用，其他输入取消创建') -ne 'y') {
            throw '已取消使用本地镜像。移走镜像后可查询 Apple 目录。'
        }
        if ((Get-Item -LiteralPath $image).Length -lt 12GB) { throw '完整安装镜像过小，请核对文件是否完整。' }
        return @('--installer',$image)
    }
    # Online recovery installs the newest release. Only the full offline installer pins a point release.
    return @('--macos','26.4','--offline')
}

# Only the pinned reims-ctl's stock q35 profile. Do not rewrite vm.toml or the EFI disk.
function Assert-CompatVM([string]$Ctl, $VM) {
    if (!$VM -or $VM.state -ne 'stopped' -or !$VM.dir) {
        throw '兼容启动只用于已安装且已关机的 26.4 虚拟机。首次安装请用「启动 macOS」。'
    }
    $info = @(& $Ctl show $vmName)
    if ($LASTEXITCODE -ne 0 -or !($info -match '^\s+installer\s+none\s*$')) {
        throw '无法确认安装盘已弹出。请先正常完成安装并联网。'
    }
    if (!($info -match '^\s+graphics\s+reims-vgpu,') -or
        !($info -match '^\s+cpu model\s+Skylake-Client-noTSX-IBRS\s*$') -or
        ($info -match '^\s+extra args\s+')) {
        throw '兼容启动需要默认 CPU、reims-vgpu 且无额外 QEMU 参数。可使用普通启动。'
    }
    # show omits cpu_flags. Accept only the single line emitted by this version.
    $settings = @(Get-Content -LiteralPath (Join-Path $VM.dir 'vm.toml') -Encoding UTF8 -ErrorAction Stop)
    $flags = @($settings -match '^\s*cpu_flags\s*=')
    if ($flags.Count -ne 1 -or $flags[0].Trim() -cne 'cpu_flags = "+ssse3,+sse4.2,+popcnt,+avx,+aes,+xsave,+xsaveopt,check"') {
        throw 'CPU 标志不符合默认配置。为避免冲突，请使用普通启动。'
    }
}

function Start-ReimsVM([string]$Ctl, [string]$Operation) {
    $checks = & $Ctl doctor
    $code = $LASTEXITCODE
    $checks | Out-Host
    Assert-ReimsDiagnostics $checks $code
    & $Ctl gpus
    if ($LASTEXITCODE -ne 0) { throw '无法列出 Vulkan 显卡。' }
    if ($Operation -eq 'Check') { return }
    if ($Operation -eq 'Manage') {
        & $Ctl tui
        if ($LASTEXITCODE -ne 0) { throw '管理界面退出异常。' }
        return
    }
    $json = & $Ctl list --json
    if ($LASTEXITCODE -ne 0 -or !(($json -join ' ') -match '^\s*\[.*\]\s*$')) { throw '无法读取虚拟机列表。' }
    $list = ($json -join ' ') | ConvertFrom-Json
    $vm = $list | Where-Object { $_.name -eq $vmName }
    if ($Operation -eq 'Eject') {
        if (!$vm) { throw "未找到 26.4 专用虚拟机 $vmName。" }
        if ($vm.state -ne 'stopped') { throw '请在 26.4 桌面正常关机后，再完成安装并联网。' }
        if ((Read-Host '请确认已进入过 26.4 桌面并正常关机。现在弹出安装盘并启用 NAT 联网？[y/N]') -ne 'y') { return }
        & $Ctl eject $vmName
        if ($LASTEXITCODE -ne 0) { throw '未能弹出安装盘。' }
        & $Ctl set $vmName --network true --ssh-port 0
        if ($LASTEXITCODE -ne 0) { throw '安装盘已弹出，联网设置未成功。可在关机状态重试「完成安装并联网」。' }
        Write-Host '已弹出安装盘并启用 NAT。下次启动后在 Mac 终端运行 sw_vers -productVersion 确认版本。'
        return
    }
    $startOptions = @()
    if ($Operation -eq 'Compat') {
        Assert-CompatVM $Ctl $vm
        # One start only. Keep reims-ctl's -cpu, WHPX, GPU and frequency reporting.
        $startOptions = @('--extra-args', '-global x86_64-cpu.hypervisor=off')
        Write-Host '本次尝试 CPU 兼容模式。若启动、图形或计时异常，关机后使用普通启动。'
    }
    $display = @(Get-DisplayOptions $DisplayMode)
    if (!$vm) {
        if ($list | Where-Object { $_.name -eq 'mba-tahoe' }) {
            Write-Host '检测到旧版 mba-tahoe。可在「管理虚拟机」中打开它。26.4 使用单独的磁盘。'
        }
        Show-GpuResources $true
        Write-Host "新建 $vmName（4 vCPU、8 GiB、128 GiB 动态盘）。使用本地完整镜像或向 Apple 查询 26.4（约 18 GB）。"
        Write-Host '安装期间虚拟机断网。26.4 缺少后续安全更新，不能保证 Apple 账号登录。'
        if ((Read-Host '请确认已关闭其他虚拟机、空间充足且符合 Apple 许可。现在创建并启动？[y/N]') -ne 'y') { return }
        $installer = @(Get-InstallerOptions $packageDir)
        & $Ctl create $vmName @installer --network false --graphics reims-vgpu --gpu auto --cpus 4 --memory 8G --disk-size 128G @display --prev-lang 'zh-Hans:252' --ssh-port 0
        if ($LASTEXITCODE -ne 0) { throw '26.4 创建失败。检查主机网络、磁盘空间和 Apple 目录。若版本已下架，可按 GPU.md 使用本地 26.4 镜像。不会自动改装其他版本。' }
        Write-Host '在恢复环境的磁盘工具中，仅将新建的空白 QEMU 系统盘初始化为 GUID / APFS，命名 Macintosh HD。'
        if ($installer[0] -eq '--installer' -and $installer[1] -like '*-createinstallmedia.img') {
            Write-Host '退出磁盘工具，在本地安装界面选择「安装 macOS Tahoe」，选择新建的 Macintosh HD。'
        } else {
            Write-Host '退出磁盘工具，在「实用工具 → 终端」中运行以下命令，不要选择在线重新安装：'
            Write-Host 'sh /Volumes/Installer/install-macos.sh' -ForegroundColor Cyan
        }
        if ($installer[0] -eq '--installer') { Write-Host '完成安装并弹出安装盘前不要移动或改写本地镜像。' }
        Write-Host '进入桌面后正常关机，然后点击「完成安装并联网」。'
        if ($FromLauncher) { [void](Read-Host '请记下安装命令，按回车开机') }
    } elseif ($vm.state -eq 'running') {
        Write-Host '加速版已在运行。'
        return
    } elseif ($vm.state -ne 'stopped') {
        throw "虚拟机状态为 $($vm.state)，请使用 -Action Manage 检查，不会重新创建。"
    } else {
        Show-GpuResources $false
        if ($DisplayMode -ne 'Keep') {
            & $Ctl set $vmName @display
            if ($LASTEXITCODE -ne 0) { throw '显示设置未能应用。请用管理界面核对配置，再选择保留设置启动。' }
        }
    }
    Write-Host 'Ctrl+Alt+Win 把快捷键交还 Windows。请在 macOS 内关机，避免强制断电。'
    & $Ctl start $vmName @startOptions
    if ($LASTEXITCODE -ne 0) { throw '启动失败，请检查 WHPX、显卡驱动和可用内存。' }
}

function Start-GpuTrial {
    if ($env:OS -ne 'Windows_NT' -or $env:PROCESSOR_ARCHITECTURE -ne 'AMD64') { throw '此入口需要 64 位 x86 Windows。' }
    Write-Host '独立试用 · reims-vgpu Beta · macOS Tahoe 26.4 离线安装。不访问 VMware 的磁盘。'
    $root = Join-Path $env:LOCALAPPDATA 'Mac-Blue-Apple\Reims'
    $tools = Join-Path $root $package
    if (!(Test-Path -LiteralPath $tools)) {
        $drive = [IO.DriveInfo]::new([IO.Path]::GetPathRoot($root))
        if ($drive.AvailableFreeSpace -lt 5GB) { throw '安装加速组件前请先腾出 5 GiB 空间。' }
        Write-Host "将安装第三方预编译包 steelbrain/reims-vgpu $version 到 $root。下载约 358 MiB，解压约 1.6 GiB。"
        if ((Read-Host '是否获取、校验并运行该版本的主机检测？[y/N]') -ne 'y') { return }
        Install-ReimsPackage $root (Join-Path $packageDir "$package.zip")
    } else { Assert-ReimsTools $tools }
    # 子进程只使用独立目录和发布包自带的 QEMU。退出时还原当前 PowerShell 环境。
    $previous = @{}
    $scoped = @{
        REIMS_CTL_CONFIG_DIR = (Join-Path $root 'config')
        REIMS_CTL_DATA_DIR = (Join-Path $root 'data')
        REIMS_CTL_QEMU = $null
        REIMS_CTL_UTIL = $null
    }
    try {
        foreach ($key in $scoped.Keys) {
            $previous[$key] = [Environment]::GetEnvironmentVariable($key)
            [Environment]::SetEnvironmentVariable($key, $scoped[$key])
        }
        Start-ReimsVM (Join-Path $tools 'bin/reims-ctl.exe') $Action
    } finally {
        foreach ($key in $previous.Keys) { [Environment]::SetEnvironmentVariable($key, $previous[$key]) }
    }
}

if ($MyInvocation.InvocationName -ne '.') {
    try {
        Start-GpuTrial
        if ($FromLauncher -and $Action -in 'Check','Eject') { [void](Read-Host '按回车返回启动器') }
    }
    catch {
        Write-Host "加速版未完成：$($_.Exception.Message)" -ForegroundColor Red
        if ($FromLauncher) { [void](Read-Host '按回车返回启动器') }
        exit 1
    }
}
