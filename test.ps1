# Builds and runs the tests. Uses only the C# compiler that ships with Windows.
$ErrorActionPreference = 'Stop'
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$out = Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Force $out | Out-Null
$refs = "$fw\WPF\PresentationCore.dll", "$fw\WPF\WindowsBase.dll", "$fw\System.Xaml.dll", "$fw\System.Web.Extensions.dll" | ForEach-Object { "/r:$_" }
$src = @(Get-ChildItem (Join-Path $PSScriptRoot 'tests') -Filter *.cs | ForEach-Object FullName)
$src += @(Get-ChildItem (Join-Path $PSScriptRoot 'src') -Filter 'Core*.cs' -ErrorAction SilentlyContinue | ForEach-Object FullName)
& "$fw\csc.exe" /nologo /target:exe "/out:$out\DiscoverTests.exe" $refs $src
if ($LASTEXITCODE -ne 0) { exit 1 }
Push-Location (Join-Path $PSScriptRoot 'tests')
try { & "$out\DiscoverTests.exe" } finally { Pop-Location }
exit $LASTEXITCODE
