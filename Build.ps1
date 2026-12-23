#requires -Version 5.1
[CmdletBinding()]
param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot 'downloads'),
    [string]$MonoCompiler,
    [switch]$Test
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
    $sums = foreach ($edition in 'VMware','GPU') {
        $name = "MacBlue-$edition.exe"
        $outFile = Join-Path $dest $name
        $options = @('-target:winexe',"-out:$outFile",'-win32icon:launcher/Blue.ico',
                     '-resource:launcher/Blue.png,Blue.png','-resource:launcher/Nocturne.png,Nocturne.png')
        $resources = @('FrameTest.html','README.md','GPU.md','Terminal.command','AppleAccount.command')
        if ($edition -eq 'GPU') {
            $options += '-define:GPU'
            $resources += 'TryGPU.ps1'
        } else { $resources += 'Setup.ps1','Smooth.command' }
        foreach ($resource in $resources) { $options += "-resource:$resource,$resource" }
        $options += 'launcher/Launcher.cs','launcher/Nocturne.cs','launcher/Gilding.cs'
        Invoke-Compiler $options | Out-Host
        if ($Test) {
            $testExe = Join-Path $dest 'Test-Launcher.exe'
            Invoke-Compiler @('-target:exe',"-out:$testExe",'tests/Test-Launcher.cs') | Out-Host
            if ($MonoCompiler) { & $compiler $testExe $outFile | Out-Host }
            else { & $testExe $outFile | Out-Host }
            if ($LASTEXITCODE -ne 0) { throw "$name 界面测试失败。" }
        }
        (Get-FileHash -LiteralPath $outFile -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + $name
    }
    [IO.File]::WriteAllLines((Join-Path $dest 'SHA256SUMS'),[string[]]$sums,[Text.Encoding]::ASCII)
    $sums
} finally { Pop-Location }
