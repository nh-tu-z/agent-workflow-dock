<#
.SYNOPSIS
  Builds the Windows installer for AgentDock with Velopack.

.OUTPUTS
  artifacts/releases/win-<arch>/
    AgentDock-win-Setup.exe     per-user installer (no admin), Start Menu + Desktop shortcut, uninstall entry
    AgentDock-win-Portable.zip  portable build
    *.nupkg + releases.win.json update feed (upload to GitHub Releases)

.EXAMPLE
  ./build/pack-windows.ps1 -Version 0.1.0
  ./build/pack-windows.ps1 -Version 0.1.0 -Arch arm64
  ./build/pack-windows.ps1 -Version 0.1.0 -SignParams '/fd sha256 /tr http://timestamp.digicert.com /td sha256 /f cert.pfx /p ****'
#>
param(
    [string]$Version = "0.1.0",
    [ValidateSet("x64", "arm64")] [string]$Arch = "x64",
    [string]$Channel = "win",
    # Optional: signtool parameters (Authenticode). Leave empty for unsigned dev builds.
    [string]$SignParams = "",
    # Optional: Azure Trusted Signing metadata.json path.
    [string]$AzureTrustedSignFile = "",
    # Keep existing artifacts/releases/<rid> contents (set when generating delta packages against an older release).
    [switch]$KeepPreviousReleases
)

$ErrorActionPreference = "Stop"
$root    = Resolve-Path "$PSScriptRoot/.."
$rid     = "win-$Arch"
$publish = Join-Path $root "artifacts/publish/$rid"
$out     = Join-Path $root "artifacts/releases/$rid"

Remove-Item $publish -Recurse -Force -ErrorAction SilentlyContinue
if (-not $KeepPreviousReleases) {
    Remove-Item $out -Recurse -Force -ErrorAction SilentlyContinue
}
New-Item -ItemType Directory -Force $publish, $out | Out-Null

Write-Host "==> Publishing CLI (agentdock.exe)"
dotnet publish "$root/src/AgentDock.Cli" -c Release -r $rid --self-contained true `
    -p:Version=$Version -o $publish
if ($LASTEXITCODE) { throw "publish cli failed" }

Write-Host "==> Publishing desktop app ($rid, v$Version)"
dotnet publish "$root/src/AgentDock.Desktop" -c Release -r $rid --self-contained true `
    -p:Version=$Version -o $publish
if ($LASTEXITCODE) { throw "publish desktop failed" }

Write-Host "==> Packing with Velopack"
dotnet tool restore | Out-Null
$vpkArgs = @(
    "pack",
    "--packId", "AgentDock",
    "--packVersion", $Version,
    "--packTitle", "AgentDock",
    "--packAuthors", "AgentDock",
    "--packDir", $publish,
    "--mainExe", "AgentDockDesktop.exe",
    "--icon", "$root/src/AgentDock.Desktop/Assets/agentdock.ico",
    "--channel", $Channel,
    "--runtime", $rid,
    "--outputDir", $out
)
if ($SignParams)           { $vpkArgs += @("--signParams", $SignParams) }
if ($AzureTrustedSignFile) { $vpkArgs += @("--azureTrustedSignFile", $AzureTrustedSignFile) }

dotnet vpk @vpkArgs
if ($LASTEXITCODE) { throw "vpk pack failed" }

Write-Host "==> Done. Installer:" -ForegroundColor Green
Get-ChildItem $out | Select-Object Name, @{ n = "MB"; e = { [math]::Round($_.Length / 1MB, 1) } } | Format-Table
