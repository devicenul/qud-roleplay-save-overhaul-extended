<#
.SYNOPSIS
    Mirrors the shippable mod/ directory to the local Caves of Qud Mods folder.
.DESCRIPTION
    Windows PowerShell 5.1-compatible deployment script. Uses robocopy /MIR while
    preserving any existing workshop.json in the destination directory (/XF workshop.json).
    Refuses to touch any path under steamapps\workshop, and warns if the legacy
    RoleplaySaveSystemOverhaulExtended folder still exists.
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [Parameter()]
    [string]$Destination = (Join-Path $env:USERPROFILE 'AppData\LocalLow\Freehold Games\CavesOfQud\Mods\nullstr_RoleplaySaveSystemOverhaulExtended'),

    [Parameter()]
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$sourceDir = Join-Path $repoRoot 'mod'

if (-not (Test-Path -LiteralPath $sourceDir -PathType Container)) {
    throw "Source mod directory not found: $sourceDir"
}

$manifestPath = Join-Path $sourceDir 'manifest.json'
if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) {
    throw "Expected manifest.json not found in source directory: $manifestPath"
}

$resolvedSource = (Resolve-Path -LiteralPath $sourceDir).ProviderPath
$fullDest = [System.IO.Path]::GetFullPath($Destination)

# Safety guard: never touch Steam Workshop content directories.
if ($fullDest -match '(?i)steamapps[\\/]workshop') {
    throw "Refusing to deploy to a Steam Workshop path: $fullDest"
}

$legacyDest = [System.IO.Path]::GetFullPath((Join-Path $env:USERPROFILE 'AppData\LocalLow\Freehold Games\CavesOfQud\Mods\RoleplaySaveSystemOverhaulExtended'))
if (-not [string]::Equals($fullDest, $legacyDest, [System.StringComparison]::OrdinalIgnoreCase) -and (Test-Path -LiteralPath $legacyDest -PathType Container)) {
    Write-Warning "Legacy mod folder still exists at '$legacyDest'. Remove or disable it in Caves of Qud so it does not conflict with 'nullstr_RoleplaySaveSystemOverhaulExtended'."
}

$isDryRun = $DryRun.IsPresent -or $WhatIfPreference

$robocopyArgs = @(
    $resolvedSource,
    $fullDest,
    '/MIR',
    '/XF', 'workshop.json',
    '/R:2',
    '/W:1',
    '/NP'
)

if ($isDryRun) {
    $robocopyArgs += '/L'
    Write-Host "[DryRun] Would mirror '$resolvedSource' -> '$fullDest' (preserving workshop.json)"
} else {
    if (-not (Test-Path -LiteralPath $fullDest -PathType Container)) {
        New-Item -ItemType Directory -Path $fullDest -Force | Out-Null
    }
    Write-Host "Mirroring '$resolvedSource' -> '$fullDest' (preserving workshop.json)..."
}

& robocopy @robocopyArgs
$rc = $LASTEXITCODE

# Robocopy exit codes 0-7 indicate success (with or without changes); >= 8 indicates failure.
if ($rc -ge 8) {
    throw "robocopy failed with exit code $rc"
}

# Restore the Workshop binding (gitignored backup at repo root) if the destination lacks one,
# so the Steam Workshop Uploader updates the existing item instead of creating a new one.
$workshopBackup = Join-Path $repoRoot 'workshop.json'
$workshopDest = Join-Path $fullDest 'workshop.json'
if ((Test-Path -LiteralPath $workshopBackup -PathType Leaf) -and -not (Test-Path -LiteralPath $workshopDest -PathType Leaf)) {
    if ($isDryRun) {
        Write-Host "[DryRun] Would restore workshop.json from '$workshopBackup'"
    } else {
        Copy-Item -LiteralPath $workshopBackup -Destination $workshopDest
        Write-Host "Restored workshop.json from '$workshopBackup'"
    }
}

$global:LASTEXITCODE = 0
if ($isDryRun) {
    Write-Host "[DryRun] Completed without modifying files (robocopy exit code: $rc)."
} else {
    Write-Host "Deploy completed successfully (robocopy exit code: $rc)."
}
