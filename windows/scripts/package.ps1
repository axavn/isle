# Builds the downloadable Isle for Windows: a folder with IsleWin.exe and .NET inside, zipped.
#   powershell -ExecutionPolicy Bypass -File scripts/package.ps1 [-Version 0.1.0]
# Output: out/IsleForWindows-<version>-win-x64.zip (out/ is ignored by git).
#
# The hook helper, isle-cli.exe, is published as one self-contained file: Settings › Claude Code › Install
# copies it to ~/.isle/bin, away from this folder's .NET, and Claude Code runs it there on every hook.
param([string]$Version = "0.1.0", [string]$Runtime = "win-x64")
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root "out"
$app = Join-Path $out "Isle"
$cli = Join-Path $out "cli"
$zip = Join-Path $out "IsleForWindows-$Version-$Runtime.zip"

if (Test-Path $out) { Remove-Item -Recurse -Force $out }

dotnet publish (Join-Path $root "src/IsleWin/IsleWin.csproj") -c Release -r $Runtime --self-contained true `
    -p:Version=$Version -p:DebugType=none -o $app -nologo -v q
if ($LASTEXITCODE -ne 0) { throw "publishing IsleWin failed" }

dotnet publish (Join-Path $root "src/IsleCli/IsleCli.csproj") -c Release -r $Runtime --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:Version=$Version -p:DebugType=none `
    -o $cli -nologo -v q
if ($LASTEXITCODE -ne 0) { throw "publishing isle-cli failed" }

# the framework-dependent copy the app's project reference brought along gives way to the standalone one
Get-ChildItem $app -Filter "isle-cli*" | Remove-Item -Force
Copy-Item (Join-Path $cli "isle-cli.exe") $app

Copy-Item (Join-Path $root "..\LICENSE") (Join-Path $app "LICENSE.txt")
@"
Isle for Windows $Version

1. Run IsleWin.exe. Windows may say it protected your PC (the app isn't code-signed):
   click More info, then Run anyway.
2. For the Claude Code face: right-click the Isle icon in the tray (it may be under the ^ arrow),
   Settings..., Claude Code, Install.
3. Everything else is in Settings too.

A port of Isle by Matthew Hamilton (MIT, see LICENSE.txt). Sounds: Sounds/ATTRIBUTION.txt.
More: https://github.com/axavn/isle/tree/windows-port/windows
"@ | Set-Content -Encoding utf8 (Join-Path $app "README.txt")

Compress-Archive -Path $app -DestinationPath $zip -CompressionLevel Optimal
"{0}  {1:N1} MB" -f $zip, ((Get-Item $zip).Length / 1MB)
