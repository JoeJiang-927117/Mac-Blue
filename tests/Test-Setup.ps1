#requires -Version 5.1
# 使用真实 OC4VM 包。只模拟 Apple 网络、Windows 主机与 QEMU，不启动虚拟机。
param([Parameter(Mandatory)][string]$ZipPath)

$ErrorActionPreference = 'Stop'
$zipPath = (Resolve-Path -LiteralPath $ZipPath).ProviderPath
. (Join-Path $PSScriptRoot '../Setup.ps1') -NoLaunch

function Assert-True($Condition, $Message) {
    if (!$Condition) { throw $Message }
}

function Assert-Fails([scriptblock]$Run, [string]$Pattern) {
    try { & $Run }
    catch {
        if ($_.Exception.Message -notmatch $Pattern) { throw }
        return
    }
    throw "预期失败却成功：$Pattern"
}

function Invoke-TestRecovery {
    $global:LASTEXITCODE = 0
    $expected = '-action=download -board-id=Mac-7BA5B2D9E42DDD94 -mlb=00000000000000000 -basename=sequoia -outdir=. -os-type=latest'
    Assert-True (($args -join ' ') -ceq $expected) "恢复工具参数错误：$args"
    Set-Content -LiteralPath sequoia.dmg -Value 'mock'
    Set-Content -LiteralPath sequoia.chunklist -Value 'mock'
}

$getImage = ${function:Get-RecoveryImage}
function Get-RecoveryImage([string]$Tool) {
    Assert-True ((Get-Item -LiteralPath $Tool).Length -eq 9184256) '缺少 Windows 版 macrecovery'
    & $getImage 'Invoke-TestRecovery'
}

function Invoke-TestQemu {
    $global:LASTEXITCODE = 0
    switch ($args[0]) {
        'convert' {
            Assert-True (($args[1..6] -join ' ') -eq '-p -f dmg -O vmdk sequoia.dmg') '转换参数错误'
            Set-Content -LiteralPath $args[7] -Value 'mock-disk'
            if ($mode -eq 'fail') { $global:LASTEXITCODE = 1 }
        }
        'info' {
            Assert-True (Test-Path -LiteralPath $args[4]) '未找到转换后的恢复盘'
            if ($mode -eq 'small') { '{"format":"vmdk","virtual-size":1}' }
            else { '{"format":"vmdk","virtual-size":2147483648}' }
        }
        'compare' {
            Assert-True (($args[1..5] -join ' ') -ceq '-f dmg -F vmdk sequoia.dmg') '比对参数错误'
            Assert-True (Test-Path -LiteralPath $args[6]) '恢复盘没有参与比对'
            if ($mode -eq 'mismatch') { $global:LASTEXITCODE = 1 }
        }
        default { throw "未知命令：$args" }
    }
}

$root = Join-Path ([IO.Path]::GetTempPath()) ('MBA-' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($root)
try {
    $targetPath = Join-Path $root '测试 虚拟机 [1]'
    $bad = Join-Path $root 'bad.zip'
    Set-Content -LiteralPath $bad -Value 'not a release'
    Assert-Fails { New-MacVM $targetPath 'Invoke-TestQemu' $bad } 'SHA-512'
    Write-Host 'PASS  损坏的 ZIP 被拒绝'

    $mode = 'fail'
    Assert-Fails { New-MacVM $targetPath 'Invoke-TestQemu' $zipPath } 'QEMU 转换失败'
    $mode = 'small'
    Assert-Fails { New-MacVM $targetPath 'Invoke-TestQemu' $zipPath } '恢复盘格式或容量异常'
    $mode = 'mismatch'
    Assert-Fails { New-MacVM $targetPath 'Invoke-TestQemu' $zipPath } '恢复盘内容比对失败'
    Assert-True (!(Test-Path -LiteralPath $targetPath)) '失败后不应存在目标目录'
    Assert-True (@(Get-ChildItem -LiteralPath $root -Force -Directory).Count -eq 0) '遗留临时目录'
    Write-Host 'PASS  转换失败或恢复盘异常时不发布虚拟机，清理临时目录'

    $mode = 'ok'
    New-MacVM $targetPath 'Invoke-TestQemu' $zipPath
    $config = Join-Path $targetPath 'macos.vmx'
    $lines = [IO.File]::ReadAllLines($config)
    foreach ($line in @(
        'numvcpus = "4"', 'cpuid.coresPerSocket = "2"', 'memsize = "8192"', 'ethernet0.connectionType = "nat"',
        'sata0:0.fileName = "macos.vmdk"', 'sata0:1.deviceType = "cdrom-raw"',
        'usb_xhci:0.fileName = "opencore.vmdk"', 'sata0:2.present = "TRUE"',
        'sata0:2.fileName = "sequoia.vmdk"'
    )) {
        Assert-True (@($lines -eq $line).Count -eq 1) "缺少或重复配置：$line"
    }
    Assert-True (!($lines -match '^ulm\.disableMitigations')) '应使用默认的侧信道缓解设置'
    foreach ($file in 'macos.nvram','macos.vmdk','opencore.iso','opencore.vmdk','sequoia.vmdk') {
        Assert-True (Test-Path -LiteralPath (Join-Path $targetPath $file) -PathType Leaf) "缺少 $file"
    }
    Assert-Fails { Set-VMConfiguration $config } 'SATA 0:2'
    Write-Host 'PASS  Intel 模板、硬件配置、恢复盘挂载和接口冲突保护'

    function Test-Computer {}
    function Find-VMware { 'vmware.exe' }
    $launches = [Collections.Generic.List[string]]::new()
    function Start-Process($FilePath, $ArgumentList) {
        Assert-True ($FilePath -eq 'vmware.exe') '调用了错误的程序'
        $launches.Add($ArgumentList)
    }
    function Get-CimInstance { @{ FreePhysicalMemory = 9GB / 1KB } }
    function Get-QemuImg { throw '重复运行不应安装 QEMU' }
    $VMDirectory = $targetPath
    $CheckOnly = $true
    $NoLaunch = $false
    Start-MacSetup 3>$null
    $VMDirectory = Join-Path $root 'check target'
    function Find-QemuImg { return $null }
    $messages = Start-MacSetup 3>&1
    Assert-True ("$messages" -match 'QEMU') '未提示缺少 QEMU'
    Assert-True (!(Test-Path -LiteralPath $VMDirectory) -and $launches.Count -eq 0) '检查模式不应创建或启动虚拟机'
    $VMDirectory = $targetPath
    $CheckOnly = $false
    $NoLaunch = $true
    Write-Host 'PASS  只读预检覆盖新装与已有虚拟机'
    Add-Content -LiteralPath $config -Value '# user edit'
    $before = (Get-FileHash -LiteralPath $config).Hash
    $messages = Start-MacSetup 3>&1
    Assert-True ("$messages" -match '换页') '未提示主机可用内存偏少'
    Assert-True ($launches.Count -eq 0) '-NoLaunch 不应开启虚拟机'
    $NoLaunch = $false
    Start-MacSetup 3>$null
    $Windowed = $true
    Start-MacSetup 3>$null
    Assert-True ($launches[0] -ceq ('-X "{0}"' -f $config)) '默认启动必须使用大写 -X 并为路径加引号'
    Assert-True ($launches[1] -ceq ('-x "{0}"' -f $config)) '窗口模式必须使用小写 -x'
    Write-Host 'PASS  VMware 全屏、窗口及仅配置模式'
    [void][IO.Directory]::CreateDirectory("$config.lck")
    $messages = Start-MacSetup 3>&1
    Assert-True ("$messages" -match '锁定') '未处理 VMware 锁'
    Assert-True ($launches.Count -eq 2) '已锁定的虚拟机不应再次启动'
    [IO.Directory]::Delete("$config.lck")
    Assert-Fails { New-MacVM $targetPath 'Invoke-TestQemu' $zipPath } '拒绝覆盖'
    Assert-True ((Get-FileHash -LiteralPath $config).Hash -eq $before) '已有配置被改写'
    $VMDirectory = $root
    Assert-Fails { Start-MacSetup } '目标目录已存在'
    Write-Host 'PASS  重复运行保留用户修改，拒绝覆盖其他目录'

    $recovery = Join-Path $targetPath 'sequoia.vmdk'
    [IO.File]::Delete($recovery)
    Assert-Fails { Get-ExistingVMSettings $config } 'sequoia.vmdk'
    $withoutRecovery = $lines -notmatch '^sata0:2\.'
    [IO.File]::WriteAllLines($config, $withoutRecovery)
    $existing = Get-ExistingVMSettings $config
    Assert-True ($existing['memsize'] -eq 8192) '移除恢复盘后应可正常启动'
    $snapshot = 'macos #1-000001.vmdk'
    $withSnapshot = $withoutRecovery -replace '"macos.vmdk"', ('"' + $snapshot + '"')
    [IO.File]::WriteAllLines($config, $withSnapshot)
    Assert-Fails { Get-ExistingVMSettings $config } '000001.vmdk'
    Set-Content -LiteralPath (Join-Path $targetPath $snapshot) -Value 'mock-snapshot'
    $existing = Get-ExistingVMSettings $config
    Assert-True ($existing['sata0:0.fileName'] -eq $snapshot) '快照路径读取失败'
    [IO.File]::Delete((Join-Path $targetPath 'opencore.iso'))
    Assert-Fails { Get-ExistingVMSettings $config } 'opencore.iso'
    Write-Host 'PASS  已挂载的磁盘缺失时停止，允许安装后卸下恢复盘'
} finally {
    Remove-Item -LiteralPath $root -Recurse -Force
}
