#requires -Version 5.1
[CmdletBinding()]
param(
    [string]$VMDirectory = (Join-Path $HOME 'Virtual Machines/Mac-Blue-Apple'),
    [switch]$NoLaunch
)

$ErrorActionPreference = 'Stop'
$archiveName = 'oc4vm-3.0.1.zip'
$releaseUrl = 'https://github.com/DrDonk/OC4VM/releases/download/3.0.1'
$archiveHash = 'f328a8861c823391b5bf7c0c189b5075c24701721e3a096d3d6c45db8c14b5afc2f4947e3639559f43277225b08f6335846be1b34cb0a3e3e3f3cc4771d5b9e1'

function Test-Computer {
    if ($env:OS -ne 'Windows_NT' -or ![Environment]::Is64BitProcess) {
        throw '请在 Windows 11 x64 上双击 Start.cmd。'
    }
    $cpu = Get-CimInstance Win32_Processor | Select-Object -First 1
    $pc = Get-CimInstance Win32_ComputerSystem
    Write-Host "CPU  $($cpu.Name)"
    if ($cpu.Manufacturer -ne 'GenuineIntel') { throw '此版本只使用 Intel 模板，已停止。' }
    if (!$pc.HypervisorPresent -and $cpu.VirtualizationFirmwareEnabled -eq $false) {
        throw '请在 BIOS 中启用 Intel Virtualization Technology（VT-x），重启后再试。'
    }
    if ($pc.TotalPhysicalMemory -lt 12GB) { Write-Warning '虚拟机将使用 8 GB，请确认 Windows 有足够可用内存。' }
}

function Find-VMware {
    $locations = @(
        (Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'VMware\VMware Workstation')
        (Join-Path $env:ProgramFiles 'VMware\VMware Workstation')
    )
    foreach ($key in 'HKLM:\SOFTWARE\WOW6432Node\VMware, Inc.\VMware Workstation', 'HKLM:\SOFTWARE\VMware, Inc.\VMware Workstation') {
        $locations += (Get-ItemProperty -LiteralPath $key -ErrorAction SilentlyContinue).InstallPath
    }
    foreach ($dir in $locations) {
        if (!$dir) { continue }
        $exe = Join-Path $dir 'vmware.exe'
        if (Test-Path -LiteralPath $exe -PathType Leaf) {
            $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
            if ($info.ProductMajorPart -gt 17 -or ($info.ProductMajorPart -eq 17 -and $info.ProductMinorPart -ge 6)) {
                return $exe
            }
        }
    }
    throw '请先安装 VMware Workstation Pro 17.6 或更新版本，然后重试。下载指引见 README.md。'
}

function Find-QemuImg {
    $exe = Join-Path $env:ProgramFiles 'qemu\qemu-img.exe'
    if (Test-Path -LiteralPath $exe -PathType Leaf) { return $exe }
    $app = Get-Command qemu-img.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($app) { return $app.Source }
}

function Get-QemuImg {
    $exe = Find-QemuImg
    if ($exe) { return $exe }
    $winget = Get-Command winget.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($winget) {
        $answer = Read-Host '转换恢复盘需要 QEMU。是否使用 WinGet 安装 SoftwareFreedomConservancy.QEMU？可能弹出管理员确认 [y/N]'
        if ($answer -eq 'y') {
            & $winget.Source install --exact --id SoftwareFreedomConservancy.QEMU --source winget | Out-Host
            if ($LASTEXITCODE -ne 0) { throw "WinGet 安装失败，退出码 $LASTEXITCODE。请按 README.md 手动安装 QEMU。" }
            $exe = Find-QemuImg
            if ($exe) { return $exe }
        }
    }
    throw '未找到 qemu-img.exe。请安装 QEMU，并重新双击 Start.cmd。'
}

function Expand-IntelTemplate([string]$Archive, [string]$Stage) {
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $stream = [IO.File]::OpenRead($Archive)
    try {
        $hash = (Get-FileHash -InputStream $stream -Algorithm SHA512).Hash
        if ($hash -ne $archiveHash) { throw "SHA-512 校验失败。请重新下载官方文件 $Archive" }
        $stream.Position = 0
        $zip = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Read)
        try {
            # 只取固定路径，避免解压整包或执行包内其他工具。
            $files = @('macos.vmx','macos.vmdk','macos.nvram','opencore.iso','opencore.vmdk')
            foreach ($name in $files) {
                $entry = $zip.GetEntry("vmware/intel/$name")
                [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, (Join-Path $Stage "vm/$name"))
            }
            $tool = $zip.GetEntry('tools/windows/macrecovery.exe')
            [IO.Compression.ZipFileExtensions]::ExtractToFile($tool, (Join-Path $Stage 'macrecovery.exe'))
        } finally { $zip.Dispose() }
    } finally { $stream.Dispose() }
}

function Get-RecoveryImage([string]$Tool) {
    # 与 OC4VM 3.0.1 随附的 recoveryOS 中 Sequoia 菜单项使用相同参数。
    & $Tool '-action=download' '-board-id=Mac-7BA5B2D9E42DDD94' '-mlb=00000000000000000' '-basename=sequoia' '-outdir=.' '-os-type=latest'
    if ($LASTEXITCODE -ne 0) { throw "恢复镜像下载或校验失败（$LASTEXITCODE）。请检查网络后重试。" }
}

function New-RecoveryDisk([string]$Stage, [string]$QemuImg) {
    Push-Location -LiteralPath $Stage
    try {
        Write-Host '[3/4] 从 Apple 获取恢复镜像并由 macrecovery 校验，可能需要几分钟。'
        Get-RecoveryImage (Join-Path $Stage 'macrecovery.exe')
        foreach ($file in 'sequoia.dmg', 'sequoia.chunklist') {
            if (!(Test-Path -LiteralPath $file -PathType Leaf) -or (Get-Item -LiteralPath $file).Length -eq 0) {
                throw "恢复镜像文件缺失或为空：$file"
            }
        }
        Write-Host '[4/4] 转换并挂载 VMware 恢复盘。'
        # 使用相对路径，避免部分 Windows 版 QEMU 误读中文用户名。
        $disk = 'vm/sequoia.vmdk'
        & $QemuImg convert -p -f dmg -O vmdk sequoia.dmg $disk
        if ($LASTEXITCODE -ne 0) { throw "QEMU 转换失败（$LASTEXITCODE）。请确认 QEMU 支持 DMG 格式。" }
        $metadata = & $QemuImg info --output=json -f vmdk $disk
        if ($LASTEXITCODE -ne 0) { throw 'QEMU 无法读取生成的恢复盘。' }
        $info = ($metadata -join ' ') | ConvertFrom-Json
        if ($info.format -ne 'vmdk' -or $info.'virtual-size' -lt 100MB -or !(Test-Path -LiteralPath $disk -PathType Leaf)) {
            throw '恢复盘格式或容量异常。'
        }
    } finally { Pop-Location }
}

function Set-VMConfiguration([string]$Path) {
    $lines = [IO.File]::ReadAllLines($Path)
    if ($lines -match '^\s*sata0:2\.') { throw '模板的 SATA 0:2 已被占用。' }
    # 模板已有 4 个 vCPU、8 GB 内存和 NAT。保留 VMware 默认的侧信道缓解设置。
    $lines = $lines -notmatch '^\s*ulm\.disableMitigations\s*='
    $lines = $lines -replace '^displayName\s*=.*$', 'displayName = "Mac-Blue-Apple - Sequoia"'
    $lines += @(
        'sata0:2.present = "TRUE"'
        'sata0:2.fileName = "sequoia.vmdk"'
        'sata0:2.redo = ""'
    )
    [IO.File]::WriteAllLines($Path, $lines, [Text.UTF8Encoding]::new($false))
}

function New-MacVM([string]$Target, [string]$QemuImg, [string]$Archive) {
    if (Test-Path -LiteralPath $Target) { throw "目录已存在，拒绝覆盖：$Target" }
    $parent = [IO.Path]::GetDirectoryName($Target)
    $stage = Join-Path $parent ('.mba-' + [guid]::NewGuid().ToString('N'))
    [void][IO.Directory]::CreateDirectory($stage)
    try {
        $vm = Join-Path $stage 'vm'
        [void][IO.Directory]::CreateDirectory($vm)
        if (!(Test-Path -LiteralPath $Archive -PathType Leaf)) {
            Write-Host "[2/4] 下载 OC4VM 3.0.1（约 265 MiB）并校验 SHA-512。"
            $Archive = Join-Path $stage $archiveName
            $curl = Join-Path $env:SystemRoot 'System32\curl.exe'
            & $curl --fail --location --proto '=https' --retry 2 --connect-timeout 30 --output $Archive "$releaseUrl/$archiveName"
            if ($LASTEXITCODE -ne 0) { throw "OC4VM 下载失败。可手动将 $archiveName 放在 Start.cmd 旁重试。" }
        } else {
            Write-Host '[2/4] 校验本地 OC4VM 3.0.1 压缩包的 SHA-512。'
        }
        Expand-IntelTemplate $Archive $stage
        New-RecoveryDisk $stage $QemuImg
        Set-VMConfiguration (Join-Path $vm 'macos.vmx')
        # 同卷移动，只有全部成功才发布目录。即使两次启动竞争也不覆盖目标。
        [IO.Directory]::Move($vm, $Target)
    } finally {
        Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction Continue
    }
}

function Start-MacSetup {
    Write-Host 'Mac-Blue-Apple   |   Windows 11  /  Intel  /  macOS 15 Sequoia'
    Write-Host '社区虚拟机方案。请确认符合 Apple 许可，macOS 虚拟化限符合许可条件的 Apple 品牌硬件。'
    Write-Host '[1/4] 检查处理器、虚拟化和 VMware。'
    Test-Computer
    $vmware = Find-VMware
    $target = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($VMDirectory).TrimEnd('\','/')
    $vmx = Join-Path $target 'macos.vmx'
    if (Test-Path -LiteralPath $target) {
        if (!(Test-Path -LiteralPath $vmx -PathType Leaf)) { throw "目标目录已存在，未修改任何文件。请选择新的 -VMDirectory：$target" }
        Write-Host '已有虚拟机，跳过下载和配置，不覆盖现有文件。'
    } else {
        $drive = [IO.DriveInfo]::new([IO.Path]::GetPathRoot($target))
        if ($drive.AvailableFreeSpace -lt 80GB) { Write-Warning '建议目标盘至少留出 80 GB 用于安装和后续更新。' }
        $qemuImg = Get-QemuImg
        New-MacVM $target $qemuImg (Join-Path $PSScriptRoot $archiveName)
        Write-Host '首次开机后，请在恢复界面选择“重新安装 macOS Sequoia”，目标选择 Macintosh HD。'
    }
    Write-Host "虚拟机文件：$vmx"
    if (!$NoLaunch) {
        Start-Process -FilePath $vmware -ArgumentList ('"{0}"' -f $vmx)
        Write-Host '已请求 VMware 打开配置。请在 VMware 中点击“开启此虚拟机”。'
    }
}

if ($MyInvocation.InvocationName -ne '.') {
    try { Start-MacSetup }
    catch {
        Write-Host "配置未完成：$($_.Exception.Message)" -ForegroundColor Red
        exit 1
    }
}
