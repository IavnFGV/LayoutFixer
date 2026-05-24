#Requires -Version 5.1
$ExePath = Join-Path $PSScriptRoot "publish_single\LayoutFixer.exe"

$running = Get-Process -Name "LayoutFixer" -ErrorAction SilentlyContinue

if ($running) {
    Write-Host "Already running (PID $($running.Id))." -ForegroundColor Yellow
}
else {
    Start-Process -FilePath $ExePath
    Write-Host "Launched." -ForegroundColor Green
}
