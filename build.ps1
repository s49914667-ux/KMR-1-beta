$root = $PSScriptRoot
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$src = Join-Path $root "src"
$out = Join-Path $root "КМР 1.exe"
$icon = Join-Path $root "icon.ico"

$files = Get-ChildItem $src -Filter *.cs | Sort-Object Name | ForEach-Object { $_.FullName }
$args = @(
    "/nologo", "/target:winexe", "/optimize+", "/platform:anycpu", "/codepage:65001",
    "/out:$out",
    "/r:System.dll", "/r:System.Drawing.dll", "/r:System.Windows.Forms.dll"
)
if (Test-Path $icon) { $args += "/win32icon:$icon" }
$args += $files

& $csc @args
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Built: $out"
