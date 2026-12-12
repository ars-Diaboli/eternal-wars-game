#!/usr/bin/env pwsh
# The timer for the scheduled probes (ADR-535, G11 of the code health plan): a Windows scheduled task of the current user, named "EternalWars probes",
# that runs tools/probes.ps1 (the game's and the editor's timing, with -Smoke the smoke suite) on a schedule. The task runs only while the user
# is logged on (the probes need a real window and the GPU), only on mains power, never wakes the computer, skips a time the computer was off
# or asleep, runs at normal priority (a task's default is below normal, which would slow what it times) and is stopped after -TimeLimitHours.
#
#   ./tools/schedule-probes.ps1 -Register -At 03:00 -Godot "C:\path\Godot_v4.7.2-stable_mono_win64_console.exe"
#   ./tools/schedule-probes.ps1 -Register -At 12:30 -DaysOfWeek Monday,Thursday -Smoke -Godot "..."
#   ./tools/schedule-probes.ps1 -Status            # the task, its last and next run, and the index's last line compared (the default)
#   ./tools/schedule-probes.ps1 -Unregister
#
# -Register and -Unregister say what they will create or remove and ask before doing it; -Force skips the question, -WhatIf only says it.
# Registering again replaces the task. The runs and their index are in .perf/history/ (probes.ps1).

[CmdletBinding(SupportsShouldProcess)]
param(
    # Create the task (or replace it).
    [switch]$Register,
    # Remove the task.
    [switch]$Unregister,
    # Show the task and the last run's line of the index (also what runs when no other switch is given).
    [switch]$Status,
    # The time of day the probes start, as HH:mm (required with -Register).
    [string]$At,
    # Run on these days only (Monday,Thursday: English names, separated by commas); every day without it.
    [string[]]$DaysOfWeek,
    # The Godot .NET console executable the task passes to probes.ps1 (required with -Register unless $env:GODOT is set).
    [string]$Godot = $env:GODOT,
    # The smoke suite too (probes.ps1 -Smoke).
    [switch]$Smoke,
    # More arguments for probes.ps1 (e.g. '-NoRestore', '-TimeMarginPercent', '150').
    [string[]]$ProbeArguments = @(),
    # The task is stopped after this many hours.
    [int]$TimeLimitHours = 4,
    [string]$TaskName = 'EternalWars probes',
    # Do not ask before creating or removing the task.
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$probes = Join-Path $PSScriptRoot 'probes.ps1'
$index = Join-Path $root '.perf/history/index.csv'
$user = "$env:USERDOMAIN\$env:USERNAME"
if (([int]$Register.IsPresent + [int]$Unregister.IsPresent + [int]$Status.IsPresent) -gt 1) { throw 'Pass one of -Register, -Unregister and -Status.' }
if (-not $Register -and -not $Unregister) { $Status = $true }
# pwsh -File passes "Monday,Thursday" as one string: the days and the probes' arguments are split here.
$DaysOfWeek = @($DaysOfWeek | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$ProbeArguments = @($ProbeArguments | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
foreach ($day in $DaysOfWeek) {
    if ($day -notin [Enum]::GetNames([DayOfWeek])) { throw "-DaysOfWeek takes English day names (Monday, Tuesday, ...), not '$day'." }
}

# Asks for a yes, unless -Force; refuses when nobody can answer (input redirected or a non-interactive shell).
function Confirm-Step([string]$Question) {
    if ($Force) { return $true }
    if ([Console]::IsInputRedirected -or -not [Environment]::UserInteractive -or ([Environment]::GetCommandLineArgs() -contains '-NonInteractive')) {
        Write-Host 'Not confirmed: nobody can answer here. Run it again in a terminal, or pass -Force.'
        return $false
    }
    (Read-Host "$Question [y/N]") -match '^(y|yes)$'
}

function Get-Task { Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue }

if ($Register) {
    if (-not $At) { throw 'Pass -At HH:mm, the time of day the probes start.' }
    $time = [datetime]::MinValue
    if (-not [datetime]::TryParseExact($At, 'HH:mm', [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::None, [ref]$time)) {
        throw "-At takes a time as HH:mm (24 hours), not '$At'."
    }
    if (-not $Godot -or -not (Test-Path $Godot)) { throw 'Pass -Godot <path to the Godot .NET console executable> or set $env:GODOT.' }
    $Godot = (Resolve-Path $Godot).Path
    $pwsh = (Get-Process -Id $PID).Path
    $arguments = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $probes, '-Godot', $Godot)
    if ($Smoke) { $arguments += '-Smoke' }
    $arguments += $ProbeArguments
    $argumentLine = ($arguments | ForEach-Object { if ($_ -match '[\s"]' -or -not $_) { '"' + ($_ -replace '"', '\"') + '"' } else { $_ } }) -join ' '
    $when = if ($DaysOfWeek) { "every $($DaysOfWeek -join ', ') at $At" } else { "every day at $At" }
    $existing = Get-Task

    Write-Host "This creates a Windows scheduled task$(if ($existing) { ' (replacing the one there now)' }):"
    Write-Host "  name        $TaskName"
    Write-Host "  for         $user, only while logged on (no password stored; it runs in your session, in a visible window)"
    Write-Host "  when        $when"
    Write-Host "  runs        `"$pwsh`" $argumentLine"
    Write-Host "  in          $root"
    Write-Host '  conditions  only on mains power (a run that loses mains goes on and is marked so in the index); never wakes the computer;'
    Write-Host "              a time missed while it was off or asleep is skipped; one run at a time; normal priority; stopped after $TimeLimitHours h"
    Write-Host "  writes      $(Join-Path $root '.perf/history') (a folder a run, index.csv), and .shots/ with -Smoke"
    Write-Host "  each run    builds the solution, then opens the game and the map editor in a window, one after another, for some minutes$(if ($Smoke) { ', then the smoke suite (Godot windows side by side)' })"
    Write-Host "  remove it   ./tools/schedule-probes.ps1 -Unregister"
    if ($WhatIfPreference) { Write-Host 'What if: nothing created.'; exit 0 }
    if (-not (Confirm-Step 'Create it?')) { Write-Host 'Nothing created.'; exit 1 }

    $action = New-ScheduledTaskAction -Execute $pwsh -Argument $argumentLine -WorkingDirectory $root
    $trigger = if ($DaysOfWeek) { New-ScheduledTaskTrigger -Weekly -DaysOfWeek $DaysOfWeek -At $time } else { New-ScheduledTaskTrigger -Daily -At $time }
    # Not -AllowStartIfOnBatteries: it starts only on mains. Not -WakeToRun, not -StartWhenAvailable: it never wakes the computer and skips a
    # missed time. -DontStopIfGoingOnBatteries: a run stopped half-way would leave Godot running; the index marks it as not on mains.
    $settings = New-ScheduledTaskSettingsSet -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Hours $TimeLimitHours) `
        -MultipleInstances IgnoreNew -Priority 4
    $principal = New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive -RunLevel Limited
    $description = 'Eternal Wars: tools/probes.ps1 (the game''s and the editor''s timing, kept in .perf/history). See docs/technical/development.md, "Scheduled probes".'
    Register-ScheduledTask -TaskName $TaskName -Action $action -Trigger $trigger -Settings $settings -Principal $principal -Description $description -Force | Out-Null
    Write-Host "Created. ./tools/schedule-probes.ps1 -Status shows it."
    exit 0
}

if ($Unregister) {
    $task = Get-Task
    if (-not $task) { Write-Host "There is no scheduled task named '$TaskName'."; exit 0 }
    Write-Host "This removes the scheduled task '$TaskName' ($(($task.Actions | ForEach-Object { "$($_.Execute) $($_.Arguments)" }) -join '; ')). The history in .perf/history stays."
    if ($WhatIfPreference) { Write-Host 'What if: nothing removed.'; exit 0 }
    if (-not (Confirm-Step 'Remove it?')) { Write-Host 'Nothing removed.'; exit 1 }
    Unregister-ScheduledTask -TaskName $TaskName -Confirm:$false
    Write-Host 'Removed.'
    exit 0
}

# -Status: the task, then the index's last line and its comparison with the run before it.
$task = Get-Task
if (-not $task) {
    Write-Host "There is no scheduled task named '$TaskName'. ./tools/schedule-probes.ps1 -Register -At HH:mm -Godot <console exe> creates it."
}
else {
    $info = Get-ScheduledTaskInfo -TaskName $TaskName
    Write-Host "Task '$TaskName': $($task.State), for $($task.Principal.UserId) ($($task.Principal.LogonType))"
    $task.Actions | ForEach-Object { Write-Host "  runs        $($_.Execute) $($_.Arguments)" }
    foreach ($trigger in $task.Triggers) {
        $kind = $trigger.CimClass.CimClassName -replace '^MSFT_Task|Trigger$', ''
        $days = if ($trigger.CimInstanceProperties.Name -contains 'DaysOfWeek' -and $trigger.DaysOfWeek) {
            $mask = [int]$trigger.DaysOfWeek
            ' on ' + ((0..6 | Where-Object { $mask -band (1 -shl $_) } | ForEach-Object { [DayOfWeek]$_ }) -join ', ')
        }
        Write-Host "  when        $kind$days from $($trigger.StartBoundary)$(if (-not $trigger.Enabled) { ' (disabled)' })"
    }
    Write-Host "  conditions  start on battery: $(-not $task.Settings.DisallowStartIfOnBatteries); wakes the computer: $($task.Settings.WakeToRun); catches up a missed time: $($task.Settings.StartWhenAvailable); priority $($task.Settings.Priority); limit $($task.Settings.ExecutionTimeLimit)"
    $last = if ($info.LastRunTime -and $info.LastRunTime.Year -gt 2000) { "$($info.LastRunTime) (result $($info.LastTaskResult): 0 is ok, 1 a probe failed, missed a budget or a count regressed)" } else { 'never' }
    Write-Host "  last run    $last"
    Write-Host "  next run    $(if ($info.NextRunTime) { $info.NextRunTime } else { 'none' })"
}

if (-not (Test-Path $index)) {
    Write-Host "No runs yet ($index)."
    exit 0
}
$line = Import-Csv $index | Select-Object -Last 1
Write-Host "The index's last line ($index):"
$line.PSObject.Properties | Where-Object { $_.Value -ne '' } | ForEach-Object { Write-Host ('  {0,-24} {1}' -f $_.Name, $_.Value) }
& (Get-Process -Id $PID).Path -NoProfile -File $probes -CompareOnly
exit 0
