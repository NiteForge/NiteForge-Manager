param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

Write-Host "Building NiteForge Manager ($Configuration)..." -ForegroundColor Cyan
dotnet build NiteForgeManager.csproj -c $Configuration -p:DebugType=none -p:DebugSymbols=false
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$outDir = "bin\$Configuration\net462"
if (-not (Test-Path $outDir)) {
    Write-Error "Build output not found: $outDir"
    exit 1
}

# Strip any Playnite host assemblies or debug symbols defensively
Get-ChildItem -Path $outDir -Include "Playnite*.dll","Newtonsoft.Json.dll","*.pdb" -Recurse | Remove-Item -Force -ErrorAction SilentlyContinue

$yaml = Get-Content "extension.yaml" -Raw
$ver = if ($yaml -match '(?m)^Version:\s*([^\r\n]+)') { $Matches[1].Trim() } else { "1.0.0" }
$pextName = "NiteForgeManager_v${ver}.pext"

if (Test-Path $pextName) { Remove-Item $pextName -Force }
Compress-Archive -Path "$outDir\*" -DestinationPath $pextName -Force

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::OpenRead((Resolve-Path $pextName))
try {
    $entries = $zip.Entries | ForEach-Object { $_.FullName }
    Write-Host "Packaged entries:" -ForegroundColor Green
    $entries | ForEach-Object { Write-Host "  - $_" }
    if (-not ($entries -contains "extension.yaml") -or -not ($entries -contains "NiteForgeManager.dll")) {
        Write-Error "Required extension.yaml or NiteForgeManager.dll missing!"
        exit 1
    }
    $forbidden = $entries | Where-Object { $_ -match '(?i)(^|[\\/])(Playnite(\.SDK|\.Common)?|Newtonsoft\.Json)\.dll$' }
    if ($forbidden) {
        Write-Error "Forbidden host DLL found in package: $($forbidden -join ', ')"
        exit 1
    }
} finally {
    $zip.Dispose()
}

$hash = (Get-FileHash $pextName -Algorithm SHA256).Hash
Write-Host "`nBuilt $pextName successfully! SHA-256: $hash" -ForegroundColor Green
