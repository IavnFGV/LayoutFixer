# Installs the program, updates it to the next build and removes it, for real. Only for a disposable Windows.
# Nothing is stopped except what this script started.
# -Calm also measures the processor at rest, two minutes more; -Memory watches the memory for ten minutes.
param([string]$SetupPath, [string]$NextSetup, [switch]$Calm, [switch]$Memory)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
if (-not $SetupPath) { $SetupPath = "$root\dist\*-setup.exe" }
if (-not $NextSetup) { $NextSetup = "$root\dist\next\*-setup.exe" }
$setup = (Get-Item $SetupPath).FullName
$next = (Get-Item $NextSetup).FullName
function Get-Version($file) { [IO.Path]::GetFileName($file) -replace '^PocketIris-(.+)-win-x64-setup\.exe$', '$1' }
if ((Get-Version $setup) -eq (Get-Version $next)) { throw 'Two different builds are required' }
if (Test-Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{6E0B7C52-3F0E-4C57-9B1B-6C7D5A3E4F18}_is1') { throw 'The program is installed on this computer. The test would replace it.' }
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if (Get-ItemProperty $runKey -Name LayoutFixer -ErrorAction SilentlyContinue) { throw 'Autostart is already taken.' }
$work = Join-Path ([IO.Path]::GetTempPath()) ('pocket-iris-' + [guid]::NewGuid().ToString('N'))
$app = Join-Path $work ((-join [char[]](0x41F, 0x440, 0x43E, 0x432, 0x435, 0x440, 0x43A, 0x430)) + ' 1') # A Russian name with a space.
$exe = "$app\app\LayoutFixer.exe"
$snapshot = "$work\running.txt"
$menu = [Environment]::GetFolderPath('Programs')
$names = 'Busy Iris', (-join [char[]](0x418, 0x440, 0x438, 0x441)) # The language of Windows decides.
$oldData = $env:LOCALAPPDATA
$env:LOCALAPPDATA = "$work\data"
$demoData = "$env:LOCALAPPDATA\LayoutFixer\demo"
$window = $worker = $null
# With the UTF-8 code page Windows PowerShell starts the input of every program with a byte order mark.
[Console]::InputEncoding = New-Object Text.UTF8Encoding($false)

function Check($Condition, $What) { if (-not $Condition) { throw "FAILED: $What" }; Write-Host "ok  $What" }
function Run($File, $Arguments) {
    # Not -Wait: it would also wait for the program that the installer starts.
    $process = Start-Process $File -ArgumentList $Arguments -PassThru
    $null = $process.Handle # Without it the exit code is lost.
    if (-not $process.WaitForExit(180000)) { throw "$File does not finish" }
    $process.ExitCode
}
function Install($File, $More = @()) { Run $File (@('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/SP-', "/LOG=`"$work\setup.log`"", "/DIR=`"$app`"") + $More) }
function Guard($More = @()) {
    Run 'powershell.exe' (@('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$app\installer\processes.ps1`"", '-Root', "`"$app`"", '-Snapshot', "`"$snapshot`"") + $More)
}
function Wait-Window($Process, $What) {
    foreach ($i in 1..80) { $Process.Refresh(); if ($Process.HasExited -or $Process.MainWindowHandle -ne [IntPtr]::Zero) { break }; Start-Sleep -Milliseconds 500 }
    Check (-not $Process.HasExited -and $Process.MainWindowHandle -ne [IntPtr]::Zero) $What
}
# Closing the window only hides it: the program lives near the clock.
function Leave($Process, $What) {
    $leave = [Threading.EventWaitHandle]::OpenExisting("Local\LayoutFixer.Exit.$($Process.Id)")
    [void]$leave.Set()
    $leave.Dispose()
    Check ($Process.WaitForExit(15000)) $What
}
# style/rules.md of Busy Garden: less than 1 % of one core in a minute.
function Test-Processor($Process, $What) {
    $Process.Refresh(); $before = $Process.TotalProcessorTime.TotalMilliseconds; $clock = [Diagnostics.Stopwatch]::StartNew()
    Start-Sleep 60
    $Process.Refresh(); $share = 100 * ($Process.TotalProcessorTime.TotalMilliseconds - $before) / $clock.ElapsedMilliseconds
    Check ($share -lt 1) ('processor at rest, {0}: {1:0.000} % of one core in a minute, {2:0} ms since the start before it' -f $What, $share, $before)
}
# And no more than 10 % of memory in ten minutes.
function Test-Memory($Process) {
    $Process.Refresh(); $first = $most = $Process.PrivateMemorySize64
    foreach ($minute in 0..10) {
        if ($minute) { Start-Sleep 60 }
        $Process.Refresh(); $now = $Process.PrivateMemorySize64
        if ($now -gt $most) { $most = $now }
        Write-Host ('    minute {0}: private {1:0.0} MB, working set {2:0.0} MB, handles {3}' -f $minute, ($now / 1MB), ($Process.WorkingSet64 / 1MB), $Process.HandleCount)
    }
    Check ($most -le 1.1 * $first) ('memory at rest: the most is {0:+0.0;-0.0;0.0} % in ten minutes' -f (100 * ($most / $first - 1)))
}
function Start-Iris { $process = Start-Process $exe '--demo' -PassThru; $null = $process.Handle; Wait-Window $process 'the program is on the screen'; $process }
function Read-Worker { $line = $worker.StandardOutput.ReadLineAsync(); if (-not $line.Wait(60000)) { throw 'The updater did not answer' }; $line.Result }

[void](New-Item "$demoData\updates" -ItemType Directory -Force)
try {
    Check ((Install $setup '/TASKS=autostart') -eq 0) 'installs silently'
    Check ((Get-Item $exe).VersionInfo.ProductVersion.StartsWith((Get-Version $setup))) 'the version is right'
    Check ((Get-ItemProperty $runKey).LayoutFixer -eq "`"$exe`"") 'it will start together with Windows'
    Check (Test-Path "$app\app\licenses\Onest-OFL.txt") 'the licence of the font is there'

    # The work itself with the real keys: a copied text, Ctrl+Alt+F8, the corrected text in the clipboard.
    $window = Start-Process $exe -PassThru
    $null = $window.Handle
    Wait-Window $window 'the first start shows the settings'
    Set-Clipboard 'ghbdtn'
    Add-Type -Namespace Test -Name Keys -MemberDefinition '[DllImport("user32.dll")] public static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);'
    foreach ($key in 0x11, 0x12, 0x77) { [Test.Keys]::keybd_event($key, 0, 0, [UIntPtr]::Zero) }
    foreach ($key in 0x77, 0x12, 0x11) { [Test.Keys]::keybd_event($key, 0, 2, [UIntPtr]::Zero) }
    Start-Sleep 2
    Check ((Get-Clipboard -Raw) -ceq 'ghbdtn') 'the clipboard is not changed without a yes'
    foreach ($up in 0, 2) { [Test.Keys]::keybd_event(0x0D, 0, $up, [UIntPtr]::Zero) } # Enter agrees.
    $hello = -join [char[]](0x43F, 0x440, 0x438, 0x432, 0x435, 0x442)
    foreach ($i in 1..40) { if ((Get-Clipboard -Raw) -ceq $hello) { break }; Start-Sleep -Milliseconds 250 }
    Check ((Get-Clipboard -Raw) -ceq $hello) 'the key combination corrects the copied text'
    Start-Sleep 6 # The hint plays to its end.
    Check (-not $window.HasExited) 'the program works on after the hint'
    $journal = Get-Content "$env:LOCALAPPDATA\LayoutFixer\events.jsonl" -Raw -Encoding UTF8
    $journal | Out-Host
    Check ($journal -match 'fix_layout' -and $journal -notmatch 'crash|ghbdtn' -and -not $journal.Contains($hello)) 'the journal knows about it, but not the text'
    [void]$window.CloseMainWindow()
    foreach ($i in 1..40) { $window.Refresh(); if ($window.MainWindowHandle -eq [IntPtr]::Zero) { break }; Start-Sleep -Milliseconds 250 }
    Check (-not $window.HasExited -and $window.MainWindowHandle -eq [IntPtr]::Zero) 'the cross only hides the window'
    $second = Start-Process $exe -PassThru
    Check ($second.WaitForExit(30000)) 'a second start does not stay'
    Wait-Window $window 'it shows the window of the first one'
    if ($Calm) { Start-Sleep 20; Test-Processor $window 'the window is open' }
    [void]$window.CloseMainWindow()
    Start-Sleep 2
    if ($Calm -or $Memory) { Start-Sleep 20 } # After the start it settles.
    if ($Calm) { Test-Processor $window 'the window is hidden' }
    if ($Memory) { Test-Memory $window }
    Leave $window 'it leaves when the installer asks, with the window hidden'

    '{"HotkeyModifiers":6,"HotkeyVk":120}' | Set-Content "$demoData\settings.json" -Encoding ASCII
    'old' | Set-Content "$app\app\old-module.dll"
    $window = Start-Iris
    Check ((Install $next) -ne 0) 'a silent update refuses while the program runs'
    Check (-not $window.HasExited -and (Test-Path "$app\app\old-module.dll")) 'and changes nothing'
    Check ((Guard) -eq 64) 'the running program is found'
    $seen = Get-Content $snapshot -Encoding UTF8
    [IO.File]::WriteAllLines($snapshot, [string[]]@('something else'))
    Check ((Guard '-Stop') -eq 64 -and -not $window.HasExited) 'nothing is stopped when the list has changed'
    [IO.File]::WriteAllLines($snapshot, [string[]]@($seen))
    Check ((Guard '-Stop') -eq 0 -and $window.WaitForExit(1000) -and $window.ExitCode -eq 0) 'after consent the program leaves by itself'

    # The way of the button in the updates window, without downloading.
    $window = Start-Iris
    $file = "$work\update.exe"
    Copy-Item -LiteralPath $next -Destination $file
    $digest = [Security.Cryptography.SHA256]::Create()
    $id = [BitConverter]::ToString($digest.ComputeHash([Text.Encoding]::UTF8.GetBytes($app.ToUpperInvariant()))).Replace('-', '')
    $receipt = "$demoData\updates\result-$id.txt"
    $start = New-Object Diagnostics.ProcessStartInfo "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe"
    $start.Arguments = "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File `"$app\installer\update.ps1`""
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $start.RedirectStandardInput = $start.RedirectStandardOutput = $true
    $values = @{ FILE = $file; HASH = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash; ROOT = $app; PARENT = "$($window.Id)"; PARENT_EXE = $exe
        RECEIPT = $receipt; TAG = "v$(Get-Version $next)"; DEMO = '1' }
    foreach ($name in $values.Keys) { $start.EnvironmentVariables["APP_UPDATE_$name"] = $values[$name] }
    $worker = [Diagnostics.Process]::Start($start)
    Check ((Read-Worker) -eq 'READY') 'the updater has checked the installer'
    $worker.StandardInput.WriteLine('GO')
    Check ((Read-Worker) -eq 'GO') 'the updater remembers what it is doing'
    $worker.StandardInput.WriteLine('EXIT')
    $worker.StandardInput.Close()
    Start-Sleep 1
    Check (-not $worker.HasExited -and (Test-Path "$app\app\old-module.dll")) 'it waits for the program to leave'
    $oldId = $window.Id
    Leave $window 'the program leaves'
    Check ($worker.WaitForExit(180000)) 'the update finishes'
    foreach ($i in 1..80) {
        $new = Get-CimInstance Win32_Process -Filter "Name='LayoutFixer.exe'" | Where-Object { $_.ExecutablePath -eq $exe -and $_.ProcessId -ne $oldId } | Select-Object -First 1
        if ($new) { break }
        Start-Sleep -Milliseconds 500
    }
    Check ($new -and $new.CommandLine -match '--updated --demo') 'the new program is started'
    $window = Get-Process -Id $new.ProcessId
    $null = $window.Handle
    Wait-Window $window 'and it is on the screen'
    Check ((Get-Item $exe).VersionInfo.ProductVersion.StartsWith((Get-Version $next))) 'it is the next build'
    Check (Test-Path "$app\LICENSE") 'the licence of the program is there'
    Check (-not (Test-Path -LiteralPath $receipt)) 'it has read how the update ended'
    Check (-not (Test-Path "$app\app\old-module.dll")) 'files of the old version are gone'
    $links = @($names | ForEach-Object { "$menu\$_" } | Where-Object { Test-Path $_ } | Get-ChildItem -Filter *.lnk)
    Check ($links.Count -eq 2 -and -not (Test-Path "$menu\Pocket Iris")) 'the shortcuts have the new name and no doubles'
    Check ((Get-Content "$demoData\settings.json" -Raw) -match '"HotkeyVk":\s*120') 'settings are kept'
    Check ((Get-ItemProperty $runKey).LayoutFixer -eq "`"$exe`"") 'the choice about Windows start is kept'
    Leave $window 'it leaves'

    Check ((Run "$app\unins000.exe" @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART')) -eq 0) 'uninstalls'
    foreach ($i in 1..40) { if (-not (Test-Path $app)) { break }; Start-Sleep -Milliseconds 500 }
    Check (-not (Test-Path $exe)) 'the files are gone'
    Check (-not (Get-ItemProperty $runKey -Name LayoutFixer -ErrorAction SilentlyContinue)) 'Windows does not start it any more'
    Check (-not ($names + 'Pocket Iris' | Where-Object { Test-Path "$menu\$_" })) 'the shortcuts are gone'
    Check (Test-Path "$demoData\settings.json") 'settings stay'
}
catch {
    Get-Content "$work\setup.log" -Tail 40 -ErrorAction SilentlyContinue | Out-Host
    Get-Content "$demoData\events.jsonl" -Tail 10 -ErrorAction SilentlyContinue | Out-Host
    throw
}
finally {
    if ($worker -and -not $worker.HasExited) { try { $worker.StandardInput.Close() } catch { } }
    if ($window -and -not $window.HasExited) { $window.Kill() }
    $env:LOCALAPPDATA = $oldData
}
