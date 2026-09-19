#Requires -Version 5.1
Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$RuntimePackage = "Microsoft.DotNet.DesktopRuntime.8"
$DownloadPage = "https://dotnet.microsoft.com/download/dotnet/8.0"

function Test-DesktopRuntime {
    $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
    if (-not $dotnet) {
        return $false
    }

    $runtimes = @(dotnet --list-runtimes 2>$null)
    return [bool]($runtimes | Where-Object {
        $_ -match '^Microsoft\.WindowsDesktop\.App 8\.'
    })
}

function Open-RuntimeDownloadPage {
    Write-Host "Opening the official Microsoft download page..." -ForegroundColor Yellow
    Start-Process $DownloadPage
    Write-Host "Install the Windows x64 .NET 8 Desktop Runtime (not the full SDK), then run LayoutFixer.exe." -ForegroundColor Yellow
}

Write-Host "LayoutFixer requires Microsoft .NET 8 Desktop Runtime (x64)." -ForegroundColor Cyan
Write-Host "The full .NET SDK is not required." -ForegroundColor Cyan

if (Test-DesktopRuntime) {
    Write-Host ".NET 8 Desktop Runtime is already installed." -ForegroundColor Green
    exit 0
}

$winget = Get-Command winget -ErrorAction SilentlyContinue
if (-not $winget) {
    Write-Host "WinGet is not available." -ForegroundColor Yellow
    Open-RuntimeDownloadPage
    exit 1
}

Write-Host "Installing the official Microsoft package with WinGet..." -ForegroundColor Cyan
winget install --id $RuntimePackage --exact `
    --accept-package-agreements --accept-source-agreements

if ($LASTEXITCODE -ne 0) {
    $wingetExitCode = $LASTEXITCODE
    Write-Host "Installation did not complete (WinGet exit code $wingetExitCode)." -ForegroundColor Yellow
    Open-RuntimeDownloadPage
    exit $wingetExitCode
}

Write-Host ".NET 8 Desktop Runtime installation completed." -ForegroundColor Green
Write-Host "You can now run LayoutFixer.exe." -ForegroundColor Green
