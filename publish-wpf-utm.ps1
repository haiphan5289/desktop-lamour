# NOTE: keep this file ASCII-only. Windows PowerShell 5.1 reads BOM-less UTF-8 as ANSI and breaks on non-ASCII.
# Publish DesktopLamour (WPF) as self-contained win-x64 exe - run on UTM Windows VM PowerShell.
# Matches /DEPLOY.md "Publish tu Mac (khi co code moi)" / "Buoc 2" - enforces the mandatory
# sync -> publish -> zip order the doc warns about (skipping/reordering silently zips a stale build).
#
# Usage (UTM PowerShell, from anywhere - the script cd's into its own folder):
#   C:\projects\desktop-lamour\publish-wpf-utm.ps1
#
# Result: Z:\publish\desktop-win-new.zip (visible back on Mac at
# desktop-lamour/publish/desktop-win-new.zip via the Z:\ share) - extract into
# D:\app-lamour\LamourDesktop\desktop-win\ on the target machine. Never copy
# publish\desktop-win\ directly - always go through this zip step.

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

Write-Host "[1/3] Syncing source from Z:\ ..."
.\sync.ps1

Write-Host "[2/3] Publishing DesktopLamour (win-x64, self-contained)..."
# Delete the previous publish output so the zip has no stale files.
if (Test-Path publish\desktop-win) { Remove-Item publish\desktop-win -Recurse -Force }
dotnet publish src\DesktopLamour -r win-x64 --self-contained true -c Release -o publish\desktop-win
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

# Version = build date-time (yyyyMMddHHmmss). The app compares it with the package on the server
# (see WPF ClientUpdater + BE /api/v1/client-update). Without this file the app treats itself as a dev build.
$version = Get-Date -Format "yyyyMMddHHmmss"
Set-Content -Path publish\desktop-win\version.txt -Value $version -NoNewline -Encoding ascii
Write-Host "Version: $version"

Write-Host "[3/3] Zipping to C:\projects\desktop-lamour\publish\desktop-win-new.zip, then copying to Z:\publish ..."
# Zip on the local disk first: Compress-Archive writing straight to the Z:\ (WebDAV) share can drop
# mid-write after -Force has already deleted the old zip, leaving nothing on the Mac.
$localZip = "C:\projects\desktop-lamour\publish\desktop-win-new.zip"
if (Test-Path $localZip) { Remove-Item $localZip -Force }
Compress-Archive -Path "C:\projects\desktop-lamour\publish\desktop-win\*" -DestinationPath $localZip -ErrorAction Stop
if (-not (Test-Path $localZip)) { throw "Zip was not created: $localZip" }
$localSize = (Get-Item $localZip).Length
Write-Host ("Local zip OK: {0:N1} MB" -f ($localSize / 1MB))

if (-not (Test-Path "Z:\publish")) {
    Write-Host "Z:\publish does not exist yet - creating it."
    New-Item -ItemType Directory -Path "Z:\publish" -Force | Out-Null
}
$remoteZip = "Z:\publish\desktop-win-new.zip"
$copied = $false
for ($attempt = 1; $attempt -le 3 -and -not $copied; $attempt++) {
    try {
        Copy-Item $localZip $remoteZip -Force -ErrorAction Stop
        if ((Get-Item $remoteZip -ErrorAction Stop).Length -eq $localSize) { $copied = $true }
        else { Write-Host "Attempt ${attempt}: size mismatch on Z:, retrying..." }
    } catch {
        Write-Host "Attempt ${attempt} failed: $($_.Exception.Message)"
        Start-Sleep -Seconds 3
    }
}
if (-not $copied) {
    throw "Could not copy the zip to Z:\publish. The build is fine - copy it by hand from $localZip"
}

Write-Host ""
Write-Host "Done. desktop-win-new.zip should now appear on Mac at desktop-lamour/publish/desktop-win-new.zip"
Write-Host "Next: copy desktop-win-new.zip into D:\app-lamour\updates\ on the server - every machine updates itself on next app start."
