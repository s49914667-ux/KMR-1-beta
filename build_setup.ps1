$root = $PSScriptRoot
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$game = Join-Path $root "КМР 1.exe"
$icon = Join-Path $root "icon.ico"
$readme = Join-Path $root "README.md"
$out = Join-Path $root "KMR-1-Setup-v11122026.exe"

if (-not (Test-Path $game)) { throw "Не найден 'КМР 1.exe'. Сначала соберите игру: build.ps1" }

$files = Get-ChildItem (Join-Path $root "installer") -Filter *.cs | Sort-Object Name | ForEach-Object { $_.FullName }
$files += (Join-Path $root "src\U.cs")

$args = @(
    "/nologo", "/target:winexe", "/optimize+", "/platform:anycpu", "/codepage:65001",
    "/out:$out",
    "/r:System.dll", "/r:System.Drawing.dll", "/r:System.Windows.Forms.dll"
)
if (Test-Path $icon) { $args += "/win32icon:$icon" }
$args += "/resource:$game,KMR1.exe"
if (Test-Path $readme) { $args += "/resource:$readme,README.md" }
$args += $files

& $csc @args
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Built: $out"
