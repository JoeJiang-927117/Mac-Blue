#requires -Version 5.1
<#
.SYNOPSIS
    Mac Blue Apple · Tahoe 26.7.5 (Vulkan GPU 加速) 一键部署与管理脚本
.DESCRIPTION
    支持自定义虚拟机存放路径（如 E:\Virtual Machines\tahoe，减少 C 盘占用），
    自动定位或下载校验 reims-vgpu 运行时，创建/启动 macOS Tahoe 虚拟机，
    并在安装完成后一键弹出安装盘、清理临时缓存、切换无边框全屏高刷与创建桌面快捷方式。
#>
[CmdletBinding()]
param(
    [ValidateSet('Setup', 'Start', 'Finish', 'Check', 'Gpu')]
    [string]$Action = 'Setup',
    [string]$Name = 'tahoe',
    [string]$VMDir = '',
    [int]$Cpus = 0,
    [string]$Memory = '8G',
    [string]$DiskSize = '128G',
    [string]$Gpu = '1',
    [ValidateSet('Fullscreen120', 'Fullscreen60', 'Windowed120', 'Windowed60')]
    [string]$DisplayMode = 'Fullscreen120',
    [switch]$CreateDesktopShortcut
)

$ErrorActionPreference = 'Stop'

$ReimsTag = '2026-12-22.6f5b0c8'
$ReimsZipName = "reims-vgpu-$ReimsTag-windows-x86_64.zip"
$ReimsUrl = "https://github.com/steelbrain/reims-vgpu/releases/download/$ReimsTag/$ReimsZipName"
$ReimsRoot = Join-Path $env:LOCALAPPDATA 'Mac-Blue-Apple\Reims'

function Find-ReimsCtl {
    $candidates = @(
        (Join-Path $ReimsRoot "reims-vgpu-$ReimsTag-windows-x86_64\bin\reims-ctl.exe")
    )
    $standaloneRoot = Join-Path $env:LOCALAPPDATA 'Mac-Blue-Apple\Standalone\runtime'
    if (Test-Path $standaloneRoot) {
        $candidates += Get-ChildItem $standaloneRoot -Recurse -Filter 'reims-ctl.exe' -ErrorAction SilentlyContinue | Select-Object -ExpandProperty FullName
    }
    if (Test-Path $ReimsRoot) {
        $candidates += Get-ChildItem $ReimsRoot -Recurse -Filter 'reims-ctl.exe' -ErrorAction SilentlyContinue | Select-Object -ExpandProperty FullName
    }
    foreach ($c in ($candidates | Select-Object -Unique)) {
        if ($c -and (Test-Path -LiteralPath $c -PathType Leaf)) { return $c }
    }
    return $null
}

function Ensure-ReimsRuntime {
    $ctl = Find-ReimsCtl
    if ($ctl) { return $ctl }

    Write-Host "[1/3] 未检测到本地 reims-vgpu 运行时，准备获取 $ReimsZipName ..." -ForegroundColor Cyan
    [void][IO.Directory]::CreateDirectory($ReimsRoot)
    $localZip = Join-Path $PSScriptRoot $ReimsZipName
    if (-not (Test-Path -LiteralPath $localZip -PathType Leaf)) {
        $localZip = Join-Path $ReimsRoot $ReimsZipName
        if (-not (Test-Path -LiteralPath $localZip -PathType Leaf)) {
            Write-Host "正在下载：$ReimsUrl" -ForegroundColor Yellow
            Invoke-WebRequest -Uri $ReimsUrl -OutFile $localZip -UseBasicParsing
        }
    }
    Write-Host "正在解压运行时到 $ReimsRoot ..." -ForegroundColor Cyan
    Expand-Archive -LiteralPath $localZip -DestinationPath $ReimsRoot -Force
    $ctl = Find-ReimsCtl
    if (-not $ctl) { throw "解压后未找到 reims-ctl.exe，请检查压缩包是否完整。" }
    return $ctl
}

function Get-DisplayArgs([string]$Mode) {
    switch ($Mode) {
        'Fullscreen120' { return @('--borderless', 'true',  '--refresh-rate', '120') }
        'Fullscreen60'  { return @('--borderless', 'true',  '--refresh-rate', '60') }
        'Windowed120'   { return @('--borderless', 'false', '--resolution', '16:10', '--refresh-rate', '120') }
        'Windowed60'    { return @('--borderless', 'false', '--resolution', '16:10', '--refresh-rate', '60') }
    }
}

function New-Launchers([string]$CtlPath, [string]$VmName, [string]$DirPath, [switch]$Desktop) {
    if ($DirPath -and (Test-Path -LiteralPath $DirPath)) {
        $cmdPath = Join-Path $DirPath '启动-Tahoe.cmd'
        $cmdContent = "@echo off`r`n`"$CtlPath`" start $VmName`r`nif errorlevel 1 pause`r`n"
        [IO.File]::WriteAllText($cmdPath, $cmdContent, [Text.Encoding]::ASCII)
        Write-Host "已生成启动脚本：$cmdPath" -ForegroundColor Green
        if ($Desktop) {
            $ws = New-Object -ComObject WScript.Shell
            $lnkPath = Join-Path ([Environment]::GetFolderPath('Desktop')) 'macOS Tahoe.lnk'
            $lnk = $ws.CreateShortcut($lnkPath)
            $lnk.TargetPath = $cmdPath
            $lnk.WorkingDirectory = $DirPath
            $lnk.WindowStyle = 1
            $lnk.Description = "启动 macOS Tahoe (reims-vgpu Vulkan 加速)"
            $lnk.Save()
            Write-Host "已创建桌面快捷方式：$lnkPath" -ForegroundColor Green
        }
    }
}

$ctl = Ensure-ReimsRuntime
Write-Host "使用运行时：$ctl" -ForegroundColor DarkGray

if ($Action -eq 'Check') {
    & $ctl doctor
    Write-Host ""
    & $ctl gpus
    Write-Host ""
    & $ctl list
    exit 0
}

if ($Action -eq 'Gpu') {
    & $ctl set $Name --gpu $Gpu
    & $ctl show $Name
    exit $LASTEXITCODE
}

if ($Action -eq 'Start') {
    & $ctl start $Name
    exit $LASTEXITCODE
}

if ($Action -eq 'Finish') {
    Write-Host "=== 完成安装收尾（弹盘 + 清缓存 + 切换 $DisplayMode + 快捷方式）===" -ForegroundColor Cyan
    & $ctl eject $Name
    $dArgs = Get-DisplayArgs $DisplayMode
    & $ctl set $Name @dArgs --network true --ssh-port 0
    $info = & $ctl show $Name | Out-String
    if ($info -match '(?m)^\s+directory\s+(.+?)\s*$') {
        $dir = $Matches[1].Trim()
        $img = Join-Path $dir 'installer.img'
        if (Test-Path -LiteralPath $img) {
            Remove-Item -LiteralPath $img -Force -ErrorAction SilentlyContinue
            Write-Host "已清理安装介质：$img" -ForegroundColor Green
        }
        New-Launchers -CtlPath $ctl -VmName $Name -DirPath $dir -Desktop:$true
    }
    Write-Host "如需清理 C 盘 961 MB 在线恢复缓存，请运行：& `"$ctl`" downloads delete macOS-Tahoe-online-installer.dmg" -ForegroundColor Yellow
    & $ctl show $Name
    exit 0
}

# 默认 Action = Setup
if ($Cpus -le 0) {
    $logical = [Environment]::ProcessorCount
    $Cpus = if ($logical -ge 12) { 6 } else { 4 }
}

if ([string]::IsNullOrWhiteSpace($VMDir)) {
    if (Test-Path 'E:\') {
        $VMDir = Join-Path 'E:\Virtual Machines' $Name
    } else {
        $VMDir = Join-Path (Join-Path $env:USERPROFILE 'Virtual Machines') $Name
    }
}

Write-Host "=== 环境与显卡检测 ===" -ForegroundColor Cyan
& $ctl doctor | Out-Host
& $ctl gpus | Out-Host

$existing = & $ctl list | Out-String
if ($existing -match "(?m)^$([regex]::Escape($Name))\s+") {
    Write-Host "检测到已有虚拟机 '$Name'，直接启动..." -ForegroundColor Green
    & $ctl start $Name
    exit $LASTEXITCODE
}

Write-Host ""
Write-Host "即将创建 macOS Tahoe (当前官方最新版，实测 26.7.5) 虚拟机：" -ForegroundColor Cyan
Write-Host "  名称：$Name"
Write-Host "  目录：$VMDir（虚拟磁盘不占 C 盘）"
Write-Host "  配置：$Cpus vCPU / $Memory 内存 / $DiskSize 动态盘 / GPU #$Gpu"
Write-Host "  首次安装将先以 60 Hz 窗口模式启动，便于核对磁盘与进度。"
Write-Host ""

$createArgs = @(
    'create', $Name,
    '--dir', $VMDir,
    '--macos', 'tahoe',
    '--cpus', $Cpus.ToString(),
    '--memory', $Memory,
    '--disk-size', $DiskSize,
    '--gpu', $Gpu,
    '--borderless', 'false',
    '--refresh-rate', '60'
)

& $ctl @createArgs
if ($LASTEXITCODE -ne 0) { throw "创建虚拟机失败（退出码 $LASTEXITCODE）。" }

New-Launchers -CtlPath $ctl -VmName $Name -DirPath $VMDir -Desktop:$CreateDesktopShortcut

Write-Host ""
Write-Host "虚拟机创建完成！正在启动 macOS Recovery..." -ForegroundColor Green
Write-Host "进入恢复界面后：" -ForegroundColor Yellow
Write-Host "  1. 打开「磁盘工具」-> 显示 -> 显示所有设备 -> 将约 137 GB 的 QEMU NVMe Ctrl Media 抹掉为 APFS（名称 Macintosh HD）。"
Write-Host "  2. 退出磁盘工具 -> 点「重新安装 macOS Tahoe」-> 选择 Macintosh HD，保持联网等待自动重启。"
Write-Host "  3. 进桌面后建议在「系统设置 -> 隐私与安全性」关闭文件保险箱（FileVault），并在「用户与群组」开启自动登录。"
Write-Host "  4. 正常关机后运行：.\Tahoe.cmd -Action Finish（自动弹盘、清理缓存、切无边框全屏并创建桌面快捷方式）。"
Write-Host ""

& $ctl start $Name
