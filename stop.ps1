#Requires -Version 5.1

$proc = Get-Process -Name "LayoutFixer" -ErrorAction SilentlyContinue

if ($proc) {
    $proc | Stop-Process -Force
    Write-Host "Stopped (PID $($proc.Id))." -ForegroundColor Green
}
else {
    Write-Host "Not running." -ForegroundColor Gray
}
