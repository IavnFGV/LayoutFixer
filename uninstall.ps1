#Requires -Version 5.1
Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$TaskName = "LayoutFixer"
$OutputDir = Join-Path $PSScriptRoot "publish_single"

Write-Host "`nLayoutFixer Uninstall`n" -ForegroundColor Cyan

# ------------------------------------------------------------
# 1. Stop running process
# ------------------------------------------------------------
Write-Host "[1/3] Stopping LayoutFixer..." -ForegroundColor Cyan

$proc = Get-Process -Name "LayoutFixer" -ErrorAction SilentlyContinue

if ($proc) {
    $proc | Stop-Process -Force
    Write-Host " Stopped (PID $($proc.Id))." -ForegroundColor Green
}
else {
    Write-Host " Not running." -ForegroundColor Gray
}

# ------------------------------------------------------------
# 2. Remove from Task Scheduler
# ------------------------------------------------------------
Write-Host "`n[2/3] Removing scheduled task..." -ForegroundColor Cyan

$task = Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue

if ($task) {
    Unregister-ScheduledTask -TaskName $TaskName -Confirm:$false
    Write-Host " Task '$TaskName' removed." -ForegroundColor Green
}
else {
    Write-Host " Task '$TaskName' not found." -ForegroundColor Gray
}

# ------------------------------------------------------------
# 3. Delete build output (optional)
# ------------------------------------------------------------
Write-Host "`n[3/3] Remove build output?" -ForegroundColor Cyan
Write-Host " $OutputDir" -ForegroundColor Gray

if (Test-Path $OutputDir) {
    $ans = Read-Host "Delete? [y/N]"

    if ($ans -eq "y" -or $ans -eq "Y") {
        Remove-Item -Recurse -Force $OutputDir
        Write-Host " Deleted." -ForegroundColor Green
    }
    else {
        Write-Host " Skipped." -ForegroundColor Gray
    }
}
else {
    Write-Host " Not found, skipping." -ForegroundColor Gray
}

Write-Host "`nDone. LayoutFixer has been uninstalled.`n" -ForegroundColor Green
