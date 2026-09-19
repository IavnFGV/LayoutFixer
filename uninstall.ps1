#Requires -Version 5.1
Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$TaskName = "LayoutFixer"
$OutputDir = Join-Path $PSScriptRoot "publish_single"
$RunKeyPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"

function Remove-LegacyScheduledTask {
    try {
        $task = Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue
        if ($task) {
            Unregister-ScheduledTask -TaskName $TaskName -Confirm:$false -ErrorAction Stop
            Write-Host " Legacy scheduled task '$TaskName' removed." -ForegroundColor Green
        }
        else {
            Write-Host " Legacy scheduled task not found." -ForegroundColor Gray
        }
    }
    catch {
        Write-Warning "Could not remove legacy scheduled task '$TaskName': $($_.Exception.Message)"
    }
}

Write-Host "`nLayoutFixer Uninstall`n" -ForegroundColor Cyan

# ------------------------------------------------------------
# 1. Stop running process
# ------------------------------------------------------------
Write-Host "[1/4] Stopping LayoutFixer..." -ForegroundColor Cyan

$proc = Get-Process -Name "LayoutFixer" -ErrorAction SilentlyContinue

if ($proc) {
    $proc | Stop-Process -Force
    Write-Host " Stopped (PID $($proc.Id))." -ForegroundColor Green
}
else {
    Write-Host " Not running." -ForegroundColor Gray
}

# ------------------------------------------------------------
# 2. Remove per-user autostart
# ------------------------------------------------------------
Write-Host "`n[2/4] Removing autostart registration..." -ForegroundColor Cyan

if (Get-ItemProperty -Path $RunKeyPath -Name "LayoutFixer" -ErrorAction SilentlyContinue) {
    Remove-ItemProperty -Path $RunKeyPath -Name "LayoutFixer" -ErrorAction Stop
    Write-Host " HKCU Run value 'LayoutFixer' removed." -ForegroundColor Green
}
else {
    Write-Host " HKCU Run value 'LayoutFixer' not found." -ForegroundColor Gray
}

# ------------------------------------------------------------
# 3. Remove legacy Task Scheduler registration
# ------------------------------------------------------------
Write-Host "`n[3/4] Removing legacy scheduled task..." -ForegroundColor Cyan

Remove-LegacyScheduledTask

# ------------------------------------------------------------
# 4. Delete build output (optional)
# ------------------------------------------------------------
Write-Host "`n[4/4] Remove build output?" -ForegroundColor Cyan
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
