# Rebuild data\offsets.current.bridge from a cs2-dumper output directory.
#
# The vendor bundle (data\offsets.genuine.bridge) describes the game build it
# shipped with and stops being usable the moment Valve patches client.dll. This
# script turns a fresh dump into the same .bridge record format the runtime
# already reads, with the module hashes and SizeOfImage it was built against, so
# work\run-standalone.ps1 can decide by hash whether to stage it.
#
#   # 1. dump the running game (Steam launch, not -DirectLaunch)
#   cs2-dumper.exe -o work\dumper\output
#   # 2. convert
#   pwsh -File tools\make-manifest.ps1
#
# Records:
#   header   v1 <version> <client sha256> <built> <expires> major 1 <total> <resolved> <unresolved>
#   module   <dll> <SizeOfImage>
#   build    <dll> <sha256>
#   offset   <dll> <symbol> <rva> resolved|unresolved <note>

[CmdletBinding()]
param(
    [string]$OffsetsJson = (Join-Path $PSScriptRoot '..\work\dumper\output\offsets.json'),
    [string]$GameDir,
    [string[]]$Out
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $OffsetsJson)) {
    throw "offsets json not found: $OffsetsJson - run cs2-dumper with -o work\dumper\output first"
}
$offsets = Get-Content -LiteralPath $OffsetsJson -Raw | ConvertFrom-Json

if (-not $GameDir) {
    foreach ($key in @('HKCU:\Software\Valve\Steam', 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam')) {
        if (-not (Test-Path $key)) { continue }
        $steam = (Get-ItemProperty $key -ErrorAction SilentlyContinue).SteamPath
        if ($steam) {
            $candidate = Join-Path $steam 'steamapps\common\Counter-Strike Global Offensive'
            if (Test-Path -LiteralPath (Join-Path $candidate 'game')) { $GameDir = $candidate; break }
        }
    }
}
if (-not $GameDir -or -not (Test-Path -LiteralPath $GameDir)) {
    throw "game directory not found - pass -GameDir '<...>\Counter-Strike Global Offensive'"
}
if (-not $Out) { $Out = @((Join-Path $PSScriptRoot '..\data\offsets.current.bridge')) }

function Find-Dll([string]$name) {
    $candidates = @(
        (Join-Path $GameDir "game\csgo\bin\win64\$name"),
        (Join-Path $GameDir "game\bin\win64\$name")
    )
    foreach ($c in $candidates) { if (Test-Path -LiteralPath $c) { return (Resolve-Path -LiteralPath $c).Path } }
    return $null
}

function Get-SizeOfImage([string]$path) {
    $fs = [IO.File]::OpenRead($path)
    $br = [IO.BinaryReader]::new($fs)
    try {
        $fs.Position = 0x3C; $lf = $br.ReadInt32()
        $fs.Position = $lf + 24 + 56
        return [int]$br.ReadUInt32()
    } finally { $br.Dispose(); $fs.Dispose() }
}

# The dumper reports patterns it could not match. Recording those as unresolved is
# the point: a gap is visible, a guessed address is a crash with a lying stack.
$outdated = @{ 'client.dll' = @('dwSensitivity', 'dwPlantedC4') }

$modules = @()
$builds = @()
$entries = @()

foreach ($moduleName in $offsets.PSObject.Properties.Name) {
    $dll = Find-Dll $moduleName
    if (-not $dll) { Write-Warning "module not found on disk: $moduleName"; continue }
    $modules += [pscustomobject]@{ Name = $moduleName; Size = (Get-SizeOfImage $dll) }
    $builds += [pscustomobject]@{ Name = $moduleName; Sha = (Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash.ToLowerInvariant() }

    foreach ($sym in $offsets.$moduleName.PSObject.Properties) {
        $entries += [pscustomobject]@{
            Module = $moduleName; Symbol = $sym.Name
            Rva = [uint64]$sym.Value; Resolved = $true; Note = 'dumper live-resolved'
        }
    }
    if ($outdated.ContainsKey($moduleName)) {
        foreach ($sym in $outdated[$moduleName]) {
            if ($offsets.$moduleName.PSObject.Properties.Name -contains $sym) { continue }
            $entries += [pscustomobject]@{
                Module = $moduleName; Symbol = $sym; Rva = [uint64]0
                Resolved = $false; Note = 'pattern outdated in cs2-dumper run'
            }
        }
    }
}

$total = $entries.Count
$resolvedCount = ($entries | Where-Object Resolved).Count
$unresolvedCount = $total - $resolvedCount

$clientDll = Find-Dll 'client.dll'
if (-not $clientDll) { throw 'client.dll not found under the game directory' }
$clientSha = (Get-FileHash -LiteralPath $clientDll -Algorithm SHA256).Hash.ToLowerInvariant()
$built = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add("v1`t1`t$clientSha`t$built`t-`tmajor`t1`t$total`t$resolvedCount`t$unresolvedCount`t")
$lines.Add('SDK-OFFSETS-CURRENT-V1')
foreach ($m in $modules) { $lines.Add("module`t$($m.Name)`t$($m.Size)") }
foreach ($b in $builds) { $lines.Add("build`t$($b.Name)`t$($b.Sha)") }
foreach ($e in $entries) {
    $state = if ($e.Resolved) { 'resolved' } else { 'unresolved' }
    $lines.Add("offset`t$($e.Module)`t$($e.Symbol)`t$($e.Rva)`t$state`t$([uri]::EscapeDataString($e.Note))")
}
$text = ($lines -join "`n") + "`n"

foreach ($path in $Out) {
    $full = [IO.Path]::GetFullPath($path)
    $dir = Split-Path -Parent $full
    if ($dir -and -not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
    [IO.File]::WriteAllText($full, $text, [Text.UTF8Encoding]::new($false))
    Write-Host "[manifest] $full"
}

Write-Host "[manifest] modules=$($modules.Count) offsets=$total resolved=$resolvedCount unresolved=$unresolvedCount"
Write-Host "[manifest] client.dll sha256=$clientSha"
