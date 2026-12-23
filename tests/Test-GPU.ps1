#requires -Version 5.1
param([string]$ZipPath)
. (Join-Path $PSScriptRoot '../TryGPU.ps1')

function Assert-GPU([bool]$Ok, [string]$Message) {
    if (!$Ok) { throw $Message }
}
function Assert-GPUFailure([scriptblock]$Run, [string]$Expected) {
    try { & $Run } catch {
        if ($_.Exception.Message -notmatch $Expected) { throw }
        return
    }
    throw "未能阻止异常情况：$Expected"
}

$checksOK = @('ok   host: Windows', 'ok   qemu: version', 'ok   vulkan: test',
    'ok   reims-util: version', 'ok   hypervisor platform: on, with a hypervisor running')
$noSource = 'FAIL checkout: no install record: reims-ctl update needs scripts/install-ctl.sh to have run'
Assert-ReimsDiagnostics $checksOK 0
Assert-GPUFailure { Assert-ReimsDiagnostics $checksOK 1 } '自检未通过'
Assert-GPUFailure { Assert-ReimsDiagnostics ($checksOK + $noSource + 'FAIL cpu: AVX2') 1 } '自检未通过'
Assert-GPUFailure { Assert-ReimsDiagnostics ($checksOK + 'FAIL hypervisor platform: off') 1 } 'Windows Hypervisor'
Assert-GPUFailure { Assert-ReimsDiagnostics ($checksOK + 'FAIL vulkan: no GPU') 1 } 'Vulkan GPU'
Assert-GPUFailure { Assert-ReimsDiagnostics @('ok   host: Windows') 0 } '缺少'
Write-Host 'PASS  预检拒绝不完整、无虚拟化、无 Vulkan 及其他异常结果'

$calls = [Collections.Generic.List[string]]::new()
function Invoke-FakeCtl {
    $calls.Add(($args -join ' '))
    $global:LASTEXITCODE = 0
    switch ($args[0]) {
        'doctor' { $global:LASTEXITCODE = 1; $checksOK; $noSource }
        'list' { $inventory }
        'show' { $details; if ($failShow) { $global:LASTEXITCODE = 1 } }
        'start' {
            if ($args.Count -gt 2) {
                Assert-GPU ($args.Count -eq 4 -and $args[2] -ceq '--extra-args' -and
                    $args[3] -ceq '-global x86_64-cpu.hypervisor=off') '额外 QEMU 参数必须合并为一个字符串'
            }
            if ($failStart) { $global:LASTEXITCODE = 1 }
        }
        'eject' { if ($failEject) { $global:LASTEXITCODE = 1 } }
        'create' { if ($failCreate) { $global:LASTEXITCODE = 1 } }
        'set' { if ($failSet) { $global:LASTEXITCODE = 1 } }
    }
}
function Read-Host { $consent }
function Show-GpuResources { if ($lowSpace) { throw '目标盘空间过低' } }
function Run-Case([string]$Operation) {
    $calls.Clear()
    Start-ReimsVM 'Invoke-FakeCtl' $Operation
}
$inventory = '[]'
$packageDir = Join-Path ([IO.Path]::GetTempPath()) ('no-local-media-' + [guid]::NewGuid().ToString('N'))
$consent = 'n'
Run-Case Check
Assert-GPU (($calls -join '|') -eq 'doctor|gpus') '检测不应读取或改动虚拟机'
Run-Case Start
Assert-GPU ($calls.Count -eq 3) '取消时不应创建'
$consent = 'y'
$inventory = '[{"name":"mba-tahoe","state":"stopped"}]'
Assert-GPUFailure { Run-Case Eject } '未找到 26.4'
Assert-GPU ($calls.Count -eq 3) '不能更改旧虚拟机'
$failCreate = $true
Assert-GPUFailure { Run-Case Start } '创建失败'
Assert-GPU ($calls.Count -eq 4 -and $calls[3] -match '^create mba-tahoe-26-4 --macos 26\.4 --offline --network false ') '创建失败不应启动或回退版本'
$failCreate = $false
Run-Case Start
Assert-GPU ($calls[3] -ceq 'create mba-tahoe-26-4 --macos 26.4 --offline --network false --graphics reims-vgpu --gpu auto --cpus 4 --memory 8G --disk-size 128G --borderless true --refresh-rate auto --prev-lang zh-Hans:252 --ssh-port 0') '新虚拟机参数不正确'
Assert-GPU ($calls[4] -eq 'start mba-tahoe-26-4') '应启动已创建的虚拟机'
$inventory = '[{"name":"mba-tahoe-26-4","state":"running"}]'
Run-Case Start
Assert-GPU ($calls.Count -eq 3) '运行时不应重复创建或启动'
$inventory = '[{"name":"mba-tahoe-26-4","state":"stopped"}]'
Run-Case Start
Assert-GPU ($calls.Count -eq 4 -and $calls[3] -eq 'start mba-tahoe-26-4') '已有虚拟机应直接启动'
foreach ($mode in @{
    Native = '--borderless true --refresh-rate auto'
    Steady = '--borderless true --refresh-rate 60'
    High = '--borderless true --refresh-rate 120'
    Wide = '--borderless false --refresh-rate 60 --resolution 1600x900'
    Tall = '--borderless false --refresh-rate 60 --resolution 1600x1000'
}.GetEnumerator()) {
    $DisplayMode = $mode.Key
    Run-Case Start
    Assert-GPU ($calls[3] -ceq "set mba-tahoe-26-4 $($mode.Value)" -and $calls[4] -ceq 'start mba-tahoe-26-4') '未按所选模式更新显示设置'
}
$DisplayMode = 'High'
$failSet = $true
Assert-GPUFailure { Run-Case Start } '显示设置'
Assert-GPU ($calls.Count -eq 4) '设置失败不应启动'
$failSet = $false
$lowSpace = $true
Assert-GPUFailure { Run-Case Start } '目标盘'
Assert-GPU ($calls.Count -eq 3) '空间不足应在应用设置前停止'
$lowSpace = $false
$inventory = '[]'
Run-Case Start
Assert-GPU ($calls[3] -match 'create .* --refresh-rate 120 ') '新建时应应用高刷设置'
$inventory = '[{"name":"mba-tahoe-26-4","state":"running"}]'
Run-Case Start
Assert-GPU ($calls.Count -eq 3) '已在运行不应更新显示设置'
$inventory = '[{"name":"mba-tahoe-26-4","state":"stopped"}]'
Write-Host 'PASS  显示模式与设置失败保护'
$consent = 'n'
Run-Case Eject
Assert-GPU ($calls.Count -eq 3) '用户取消不应弹出或联网'
$consent = 'y'
$failEject = $true
Assert-GPUFailure { Run-Case Eject } '未能弹出'
Assert-GPU ($calls.Count -eq 4) '弹出失败不应联网'
$failEject = $false
$failSet = $true
Assert-GPUFailure { Run-Case Eject } '联网设置未成功'
$failSet = $false
Run-Case Eject
Assert-GPU ($calls[3] -eq 'eject mba-tahoe-26-4') '弹出安装盘失败'
Assert-GPU ($calls[4] -eq 'set mba-tahoe-26-4 --network true --ssh-port 0') '弹盘后应开启 NAT 且不转发 SSH'
$inventory = '[{"name":"mba-tahoe-26-4","state":"running"}]'
Assert-GPUFailure { Run-Case Eject } '关机后'
Assert-GPU ($calls.Count -eq 3) '运行时不应弹出或联网'
Write-Host 'PASS  精确安装 26.4、旧虚拟机隔离、弹盘与联网保护'
$inventory = '[{"name":"mba-tahoe-26-4","state":"broken"}]'
Assert-GPUFailure { Run-Case Start } 'broken'
$inventory = 'unknown'
Assert-GPUFailure { Run-Case Start } '无法读取'
Write-Host 'PASS  试用版确认、创建、重复启动保护和恢复盘管理'

$root = Join-Path ([IO.Path]::GetTempPath()) ('MBA-GPU-' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($root)
try {
    $DisplayMode = 'Keep'
    $inventory = '[]'
    Assert-GPUFailure { Run-Case Compat } '已安装'
    Assert-GPU ($calls.Count -eq 3) '兼容启动不能创建虚拟机'
    $inventory = '[{"name":"mba-tahoe-26-4","state":"running"}]'
    Assert-GPUFailure { Run-Case Compat } '已关机'
    $inventory = ConvertTo-Json -InputObject @(@{name=$vmName;state='stopped';dir=$root}) -Compress
    $stock = @('  graphics      reims-vgpu, its own GPU device and macOS drivers',
        '  cpu model     Skylake-Client-noTSX-IBRS','  installer     none')
    $details = $stock
    $file = Join-Path $root 'vm.toml'
    $cpu = 'cpu_flags = "+ssse3,+sse4.2,+popcnt,+avx,+aes,+xsave,+xsaveopt,check"'
    Set-Content -LiteralPath $file -Value @('[q35]', $cpu) -Encoding UTF8
    $before = (Get-FileHash -LiteralPath $file).Hash
    Run-Case Compat
    Assert-GPU ($calls.Count -eq 5 -and $calls[3] -eq "show $vmName" -and
        $calls[4] -ceq "start $vmName --extra-args -global x86_64-cpu.hypervisor=off") '兼容启动参数不正确'
    Assert-GPU ((Get-FileHash -LiteralPath $file).Hash -eq $before) '不得持久化兼容设置'
    $failStart = $true
    Assert-GPUFailure { Run-Case Compat } '启动失败'
    Assert-GPU ($calls.Count -eq 5) '不能自动重试启动'
    $failStart = $false
    Run-Case Start
    Assert-GPU ($calls.Count -eq 4 -and $calls[3] -ceq "start $vmName") '普通启动不继承兼容设置'
    $failShow = $true
    Assert-GPUFailure { Run-Case Compat } '安装盘'
    $failShow = $false
    $details = $stock -replace 'none','installer.img'
    Assert-GPUFailure { Run-Case Compat } '安装盘'
    $details = $stock -replace 'Skylake-Client-noTSX-IBRS','host'
    Assert-GPUFailure { Run-Case Compat } '默认 CPU'
    $details = $stock -replace 'reims-vgpu','vmware-svga'
    Assert-GPUFailure { Run-Case Compat } 'reims-vgpu'
    $details = $stock + '  extra args    -cpu host,hv-passthrough'
    Assert-GPUFailure { Run-Case Compat } '额外 QEMU'
    $details = $stock
    Set-Content -LiteralPath $file -Value ($cpu -replace 'check','+hypervisor,check')
    Assert-GPUFailure { Run-Case Compat } 'CPU 标志'
    Assert-GPU ($calls.Count -eq 4) '冲突时不得启动'
    Write-Host 'PASS  兼容启动仅限已弹盘的默认配置，拒绝冲突，不持久化'
    $packageDir = $root
    $inventory = '[]'
    $img = Join-Path $root 'macOS-Tahoe-26.4-25E246-offline-installer.img'
    Set-Content -LiteralPath $img -Value 'truncated'
    $consent = 'n'
    Assert-GPUFailure { Get-InstallerOptions $root } '已取消'
    $consent = 'y'
    Assert-GPUFailure { Run-Case Start } '过小'
    Assert-GPU ($calls.Count -eq 3) '不应创建或回退'
    & {
        function Get-Item { @{Length=20GB} }
        Run-Case Start
        Assert-GPU ($calls[3].Contains("--installer $img --network false")) '本地镜像应离线使用'
        Assert-GPU ($calls[3] -notmatch '--macos') '不能混用本地镜像和目录下载'
    }
    Write-Host 'PASS  26.4 本地镜像确认、缺损拒绝和离线启动参数'
    $bad = Join-Path $root 'bad.zip'
    Set-Content -LiteralPath $bad -Value 'bad'
    Assert-GPUFailure { Install-ReimsPackage $root $bad } 'SHA-256'
    Assert-GPU (@(Get-ChildItem -LiteralPath $root -Directory -Force).Count -eq 0) '校验失败后有残留'
    Write-Host 'PASS  拒绝损坏的压缩包'
    if ($ZipPath) {
        $archive = (Resolve-Path -LiteralPath $ZipPath).ProviderPath
        Install-ReimsPackage $root $archive
        $installed = Join-Path $root $package
        Assert-ReimsTools $installed
        Assert-GPUFailure { Install-ReimsPackage $root $archive } '未覆盖'
        [IO.File]::WriteAllText((Join-Path $installed 'bin/reims-ctl.exe'), 'test')
        Assert-GPUFailure { Assert-ReimsTools $installed } '校验不符'
        Write-Host 'PASS  Windows 发布包解压、内容验证、重复安装保护及损坏检测'
    }
} finally { Remove-Item -LiteralPath $root -Recurse -Force }
