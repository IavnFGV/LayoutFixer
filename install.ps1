#Requires -Version 5.1
Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$TaskName  = "LayoutFixer"
$OutputDir = Join-Path $PSScriptRoot "publish_single"
$ExePath   = Join-Path $OutputDir "LayoutFixer.exe"
$RunKeyPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
$DotnetMin = [Version]"8.0"

$SdkUrl = "https://dotnet.microsoft.com/en-us/download/dotnet/8.0"
$RuntimeUrl = "https://dotnet.microsoft.com/en-us/download/dotnet/8.0/runtime"

function Show-InstallGuidance {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Title,

        [Parameter(Mandatory = $true)]
        [string]$Requirement,

        [Parameter(Mandatory = $true)]
        [string]$WebUrl,

        [Parameter(Mandatory = $true)]
        [string]$SearchHint,

        [Parameter(Mandatory = $true)]
        [string]$WingetId
    )

    $wingetCmd = Get-Command winget -ErrorAction SilentlyContinue

    Write-Host ""
    Write-Host " $Title" -ForegroundColor Yellow
    Write-Host ""
    Write-Host " This installer builds the app with 'dotnet publish', so $Requirement is required." -ForegroundColor White
    Write-Host ""
    Write-Host " Installation options:" -ForegroundColor White
    if ($wingetCmd) {
        Write-Host " 1. Quick install with winget:" -ForegroundColor White
        Write-Host "    winget install --id $WingetId -e" -ForegroundColor Gray
    }
    Write-Host " 2. Corporate environment: open Company Portal and search for '$SearchHint'." -ForegroundColor White
    Write-Host " 3. Direct install: if you have access to external resources and enough rights to install software, download it from Microsoft:" -ForegroundColor White
    Write-Host "    $WebUrl" -ForegroundColor Gray
    Write-Host ""
    Write-Host " After installation re-run this script in a new PowerShell window." -ForegroundColor Yellow
    Write-Host ""

    if ($wingetCmd) {
        $choice = Read-Host "Choose [W]inget, [C]ompany Portal, [M]icrosoft download page, or [N]othing? [W/c/m/n]"
    }
    else {
        $choice = Read-Host "Open [C]ompany Portal, [M]icrosoft download page, or [N]othing? [C/m/n]"
    }

    switch -Regex ($choice) {
        "^(w|W)$" {
            if ($wingetCmd) {
                & winget install --id $WingetId -e

                Write-Host ""
                Write-Host " If winget says the package is already installed, that is OK." -ForegroundColor Gray
                Write-Host " This PowerShell window may still not see 'dotnet' until you close it and open a new one." -ForegroundColor Yellow
            }
        }
        "^(m|M)$" { Start-Process $WebUrl }
        "^(n|N)$" { }
        default { Start-Process "companyportal:" }
    }
}

function Remove-LegacyScheduledTask {
    try {
        $task = Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue
        if ($task) {
            Unregister-ScheduledTask -TaskName $TaskName -Confirm:$false -ErrorAction Stop
            Write-Host " Removed legacy scheduled task '$TaskName'." -ForegroundColor Gray
        }
        else {
            Write-Host " Legacy scheduled task not found." -ForegroundColor Gray
        }
    }
    catch {
        Write-Warning "Could not remove legacy scheduled task '$TaskName': $($_.Exception.Message)"
    }
}

# ------------------------------------------------------------
# 1. Check .NET install prerequisites
# ------------------------------------------------------------
Write-Host "`n[1/5] Checking .NET prerequisites..." -ForegroundColor Cyan

$dotnetCmd = Get-Command dotnet -ErrorAction SilentlyContinue

if (-not $dotnetCmd) {
    [void](Show-InstallGuidance `
        -Title ".NET SDK is not installed or 'dotnet' is not in PATH." `
        -Requirement ".NET 8 SDK" `
        -WebUrl $SdkUrl `
        -SearchHint ".NET 8 SDK" `
        -WingetId "Microsoft.DotNet.SDK.8")
    exit 1
}

Write-Host " Found dotnet." -ForegroundColor Green

$sdks = @(dotnet --list-sdks 2>$null)
if (-not $sdks) {
    [void](Show-InstallGuidance `
        -Title ".NET SDK is not installed." `
        -Requirement ".NET 8 SDK" `
        -WebUrl $SdkUrl `
        -SearchHint ".NET 8 SDK" `
        -WingetId "Microsoft.DotNet.SDK.8")
    exit 1
}

Write-Host " Found SDK: $($sdks[-1])" -ForegroundColor Green

Write-Host "`n Checking .NET 8 Desktop Runtime..." -ForegroundColor Cyan

$runtimes = @(dotnet --list-runtimes 2>$null | Where-Object { $_ -match "Microsoft\.WindowsDesktop\.App 8\." })

if (-not $runtimes) {
    [void](Show-InstallGuidance `
        -Title ".NET 8 Desktop Runtime is not installed." `
        -Requirement ".NET 8 Desktop Runtime" `
        -WebUrl $RuntimeUrl `
        -SearchHint ".NET 8 Desktop Runtime" `
        -WingetId "Microsoft.DotNet.DesktopRuntime.8")
    exit 1
}

Write-Host " Found: $($runtimes[-1])" -ForegroundColor Green

# ------------------------------------------------------------
# 2. Stop if already running
# ------------------------------------------------------------
Write-Host "`n[2/5] Stopping running instance..." -ForegroundColor Cyan

$proc = Get-Process -Name "LayoutFixer" -ErrorAction SilentlyContinue

if ($proc) {
    $proc | Stop-Process -Force
    Start-Sleep -Milliseconds 500
    Write-Host " Stopped (PID $($proc.Id))." -ForegroundColor Green
}
else {
    Write-Host " Not running." -ForegroundColor Gray
}

# ------------------------------------------------------------
# 3. Build
# ------------------------------------------------------------
Write-Host "`n[3/5] Building..." -ForegroundColor Cyan

Push-Location $PSScriptRoot
try {
    dotnet publish -c Release -p:PublishSingleFile=true -p:DebugType=none `
        -r win-x64 --self-contained false -o $OutputDir --nologo -v quiet

    if ($LASTEXITCODE -ne 0) {
        throw "Build failed"
    }
}
finally {
    Pop-Location
}

Write-Host " Built: $ExePath" -ForegroundColor Green

# ------------------------------------------------------------
# 4. Configure per-user autostart and remove the legacy task
# ------------------------------------------------------------
Write-Host "`n[4/5] Configuring autostart..." -ForegroundColor Cyan

Remove-LegacyScheduledTask

New-Item -Path $RunKeyPath -Force | Out-Null
$StartupCommand = '"' + $ExePath + '"'
New-ItemProperty -Path $RunKeyPath -Name "LayoutFixer" -Value $StartupCommand `
    -PropertyType String -Force | Out-Null

Write-Host " Registered in HKCU Run: $StartupCommand" -ForegroundColor Green

# ------------------------------------------------------------
# 5. Launch
# ------------------------------------------------------------
Write-Host "`n[5/5] Launching LayoutFixer..." -ForegroundColor Cyan

$running = Get-Process -Name "LayoutFixer" -ErrorAction SilentlyContinue

if ($running) {
    Write-Host " Already running (PID $($running.Id)). Skipping launch." -ForegroundColor Gray
}
else {
    Start-Process -FilePath $ExePath
    Write-Host " Launched." -ForegroundColor Green
}

Write-Host "`nDone! LayoutFixer is running in the system tray.`n" -ForegroundColor Green
