#requires -Version 5.1
[CmdletBinding()]
param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot 'downloads'),
    [string]$MonoCompiler,
    [switch]$Test,
    [switch]$Fetch,
    [switch]$UsePacked,
    [switch]$VMwareOnly,
    [string]$Strip = 'strip'
)
$ErrorActionPreference = 'Stop'
$dest = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
[void][IO.Directory]::CreateDirectory($dest)
if ($MonoCompiler) {
    $compiler = (Get-Command mono-sgen -CommandType Application).Source
    $prefix = @((Resolve-Path -LiteralPath $MonoCompiler).ProviderPath)
} else {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $prefix = @()
}
$common = @('-nologo','-optimize+','-platform:x64','-codepage:65001',
            '-r:System.Windows.Forms.dll','-r:System.Drawing.dll','-r:System.Core.dll')
function Invoke-Compiler([string[]]$Options) {
    & $compiler @prefix @common @Options
    if ($LASTEXITCODE -ne 0) { throw 'C# 编译失败。' }
}
Push-Location -LiteralPath $PSScriptRoot
try {
    if (!$VMwareOnly -and !$UsePacked) {
        $pack = @('standalone/pack.py','--strip',$Strip)
        if ($Fetch) { $pack += '--fetch' }
        & python @pack
        if ($LASTEXITCODE -ne 0) { throw '组件打包失败。请检查 build/assets 和 Python 3.9+，首次可使用 -Fetch。' }
    }
    $sums = foreach ($edition in 'Standalone','VMware') {
        $name = if ($edition -eq 'Standalone') { 'MacBlue.exe' } else { 'MacBlue-VMware.exe' }
        $outFile = Join-Path $dest $name
        if ($VMwareOnly -and $edition -eq 'Standalone') {
            if (Test-Path -LiteralPath $outFile -PathType Leaf) {
                (Get-FileHash -LiteralPath $outFile -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + $name
            }
            continue
        }
        $options = @('-target:winexe',"-out:$outFile",'-win32icon:launcher/Blue.ico',
                     '-resource:launcher/Blue.png,Blue.png','-resource:launcher/Nocturne.png,Nocturne.png')
        $resources = @('FrameTest.html','Standalone.md','Terminal.command','AppleAccount.command')
        $testOptions = @()
        if ($edition -eq 'Standalone') {
            $options += '-r:System.Runtime.Serialization.dll','-r:System.IO.Compression.dll','-r:System.Xml.dll',
                        '-resource:build/runtime.zip,runtime.zip','-resource:build/runtime.sha256,runtime.sha256',
                        'standalone/Runtime.cs','standalone/Machine.cs','standalone/Dashboard.cs'
            $testClass = 'Test-Standalone'
            $testOptions += "-r:$outFile"
        } else {
            $options += '-define:VMWARE','launcher/VMware.cs','launcher/Display.cs'
            $resources += 'Setup.ps1','Smooth.command','README.md'
            $testClass = 'Test-Launcher'
        }
        foreach ($resource in $resources) { $options += "-resource:$resource,$resource" }
        $options += 'launcher/Launcher.cs','launcher/Nocturne.cs','launcher/Gilding.cs'
        Invoke-Compiler $options | Out-Host
        if ($Test) {
            $testExe = Join-Path $dest "$testClass.exe"
            $testOptions += '-target:exe',"-out:$testExe","tests/$testClass.cs"
            Invoke-Compiler $testOptions | Out-Host
            if ($MonoCompiler) { & $compiler $testExe $outFile | Out-Host }
            else { & $testExe $outFile | Out-Host }
            if ($LASTEXITCODE -ne 0) { throw "$name 测试失败。" }
        }
        (Get-FileHash -LiteralPath $outFile -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + $name
    }
    [IO.File]::WriteAllLines((Join-Path $dest 'SHA256SUMS'),[string[]]$sums,[Text.Encoding]::ASCII)
    $sums
} finally { Pop-Location }
