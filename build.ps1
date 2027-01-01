param(
    [switch]$Run
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $root "src"
$assets = Join-Path $root "assets"
$dist = Join-Path $root "dist"
$out = Join-Path $dist "GameTune.exe"

$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path $csc)) {
    throw "C# compiler (.NET Framework 4.x) not found: $csc"
}

New-Item -ItemType Directory -Force -Path $dist | Out-Null

$files = @(
    "Models.cs", "Hotkeys.cs", "Native.cs", "NvapiDvc.cs", "DisplayEngine.cs", "DisplayBackupStore.cs",
    "SettingsStore.cs", "AutostartManager.cs", "AppController.cs", "Theme.cs", "Controls.cs", "Cards.cs",
    "MainForm.cs", "MainForm.Parts.cs", "MainForm.Events.cs", "QuickPanelForm.cs", "SettingsForm.cs", "ProfileTransfer.cs", "UpdateChecker.cs", "Program.cs"
) | ForEach-Object { Join-Path $src $_ }

$refs = @(
    "System.dll", "System.Core.dll", "System.Drawing.dll", "System.Windows.Forms.dll", "System.Web.Extensions.dll"
) | ForEach-Object { "/r:" + $_ }

$argsList = @(
    "/nologo", "/target:winexe", "/platform:x64", "/optimize+", "/debug-", "/codepage:65001",
    ("/out:" + $out),
    ("/win32icon:" + (Join-Path $assets "app.ico")),
    ("/win32manifest:" + (Join-Path $assets "app.manifest"))
) + $refs + $files

Write-Host "Building GameTune..."
& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed (exit code $LASTEXITCODE)"
}

$item = Get-Item $out
Write-Host ("Built: {0} ({1:N0} KB)" -f $item.FullName, ($item.Length / 1KB))

if ($Run) {
    Start-Process -FilePath $out
}
