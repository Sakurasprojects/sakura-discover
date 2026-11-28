# Builds SakuraDiscover.exe with the C# compiler that ships with Windows. No downloads.
$ErrorActionPreference = 'Stop'
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$out = Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Force $out | Out-Null
$exe = Join-Path $out 'SakuraDiscover.exe'
$icon = Join-Path $out 'discover.ico'
$refs = "$fw\WPF\PresentationFramework.dll", "$fw\WPF\PresentationCore.dll", "$fw\WPF\WindowsBase.dll", "$fw\System.Xaml.dll", "$fw\System.Web.Extensions.dll" | ForEach-Object { "/r:$_" }
$src = Get-ChildItem (Join-Path $PSScriptRoot 'src') -Filter *.cs | ForEach-Object FullName

function Invoke-Compile($extra) {
    & "$fw\csc.exe" /nologo /target:winexe /optimize+ "/out:$exe" $refs $extra $src
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
}

# First pass lets the app draw its own icon, second pass embeds it.
Invoke-Compile @()
if (Select-String -Path $src -Pattern '--make-icon' -Quiet) {
    Start-Process $exe -ArgumentList '--make-icon', "`"$icon`"" -Wait
    Invoke-Compile @("/win32icon:$icon")
}
# Saved Roblox replies power test mode (--sandbox).
Copy-Item (Join-Path $PSScriptRoot 'tests\samples') (Join-Path $out 'samples') -Recurse -Force -ErrorAction SilentlyContinue
Write-Host "Built $exe"
