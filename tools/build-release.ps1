#!/usr/bin/env pwsh
# Release build of the game: runs the tests, exports EternalWars.Game for Windows x64 with the "Windows Desktop" preset
# (src/Apps/EternalWars.Game/export_presets.cfg), checks that the exported game starts a new game, and zips it.
#
#   ./tools/build-release.ps1 -Godot "C:\path\Godot_v4.8-stable_mono_win64_console.exe"
#
# Builds a commit, never the working tree: the commit (-Ref, HEAD by default) is checked out into a temporary git worktree, so
# uncommitted changes stay out of the release and the checkout's .import files are not rewritten. Output goes to
# build/release/ (ignored): EternalWars-windows-x64-<sha>/ (EternalWars.exe, EternalWars.pck, the .NET runtime folder) and the
# same as a .zip; a successful build removes the earlier releases there (-KeepOld keeps them). Needs the Godot .NET export templates of the editor's version (-InstallTemplates downloads them, ~1.2 GB).

param(
    [string]$Godot = $env:GODOT,
    # The commit, branch or tag to build.
    [string]$Ref = 'HEAD',
    [string]$Out = (Join-Path (Split-Path -Parent $PSScriptRoot) 'build/release'),
    # Skip the unit tests (dotnet test).
    [switch]$SkipTests,
    # Also run the Godot smoke suite (tools/smoke-godot.ps1) on the commit before exporting; takes a long while.
    [switch]$Smoke,
    # Download and install the export templates when the editor's version has none.
    [switch]$InstallTemplates,
    # Leave the temporary worktree in place (to look at a failed export).
    [switch]$KeepWorktree,
    # No .zip, only the folder.
    [switch]$NoZip,
    # Keep the earlier releases in -Out; by default a successful build removes them (their folders, zips, logs and shots).
    [switch]$KeepOld
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $Godot -or -not (Test-Path $Godot)) {
    throw 'Pass -Godot <path to the Godot .NET console executable> or set $env:GODOT.'
}

function Step([string]$what) { Write-Host "`n== $what" -ForegroundColor Cyan }

# Windows' bsdtar reads and writes zip; a GNU tar earlier on the PATH (Git Bash's) takes "C:" for a remote host.
$tar = Join-Path $env:SystemRoot 'System32/tar.exe'

$sha = (git -C $root rev-parse --short $Ref).Trim()
if ($LASTEXITCODE -ne 0) { throw "Unknown ref '$Ref'." }
$name = "EternalWars-windows-x64-$sha"
$target = Join-Path $Out $name
$logs = Join-Path $Out "$name-logs"

# Godot omits a zero patch number (4.8.stable.mono.official.<hash>).
$build = (& $Godot --version | Select-Object -Last 1).Trim()
if ($build -notmatch '^(?<number>\d+\.\d+(?:\.\d+)?)\.(?<status>[a-zA-Z0-9]+)\.mono(?:\.|$)') {
    throw "Expected a Godot .NET build, got $build."
}
$number = $Matches.number
$status = $Matches.status
$version = "$number.$status.mono"
$templates = Join-Path $env:APPDATA "Godot/export_templates/$version"
if (-not (Test-Path (Join-Path $templates 'windows_release_x86_64.exe'))) {
    if (-not $InstallTemplates) {
        throw "No export templates for $version in $templates. Run again with -InstallTemplates to download them (~1.2 GB)."
    }

    Step "Downloading the $version export templates"
    $archive = "Godot_v$number-${status}_mono_export_templates.tpz"
    $url = "https://github.com/godotengine/godot/releases/download/$number-$status/$archive"
    # Pin the official SHA512-SUMS.txt entry in source, independently of the archive download.
    $expected = @{
        'Godot_v4.8-stable_mono_export_templates.tpz' = '50110c0834c8a5bd183aba85842d6836798084f22f25874d8289f2a4605e2192b732aba35d9298deb46314765f36f8461526fa655f0660fc58495535b130992c'
        'Godot_v4.7.2-stable_mono_export_templates.tpz' = 'bb5c41d72370ed743660361f6228006f808ab04ca33abdc545d740b044f3fe057f32ae8cb7873a1bc86ddcd82ae683b9f6dfdfe4179852f2c0f1acde2ff6bd5a'
    }[$archive]
    if (-not $expected) { throw "No reviewed SHA-512 for $archive. Check the release's SHA512-SUMS.txt." }
    $download = Join-Path ([IO.Path]::GetTempPath()) "ew-templates-$([guid]::NewGuid())"
    New-Item -ItemType Directory -Force $download | Out-Null
    $tpz = Join-Path $download 'templates.tpz'
    curl.exe -sSL --fail -o $tpz $url
    if ($LASTEXITCODE -ne 0) { throw "Download failed: $url" }
    if ((Get-FileHash -LiteralPath $tpz -Algorithm SHA512).Hash -ne $expected) {
        throw "SHA-512 mismatch for $archive. The archive was not extracted."
    }
    & $tar -x -f $tpz -C $download # a .tpz is a zip, which Expand-Archive refuses by its extension
    if ($LASTEXITCODE -ne 0) { throw "Could not unpack $tpz." }
    New-Item -ItemType Directory -Force $templates | Out-Null
    Get-ChildItem (Join-Path $download 'templates') -File |
        Where-Object { $_.Name -like 'windows_*' -or $_.Name -in 'version.txt', 'icudt_godot.dat' } |
        Copy-Item -Destination $templates
    Remove-Item $download -Recurse -Force
}

# --- The commit in a worktree of its own.
$work = Join-Path ([IO.Path]::GetTempPath()) "ew-release-$sha"
if (Test-Path $work) {
    git -C $root worktree remove --force $work 2>$null
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}

Step "Checking out $Ref ($sha)"
git -C $root worktree add --detach $work $sha 2>&1 | Select-Object -Last 1
if ($LASTEXITCODE -ne 0) { throw 'git worktree add failed.' }
$work = (Get-Item $work).FullName
$app = Join-Path $work 'src/Apps/EternalWars.Game'

try {
    Step "Restoring and auditing dependencies"
    dotnet restore (Join-Path $work 'EternalWars.sln') --locked-mode -p:NuGetAudit=true -p:NuGetAuditMode=all -warnaserror
    if ($LASTEXITCODE -ne 0) { throw 'Locked restore or dependency audit failed.' }
    if (-not $SkipTests) {
        Step 'Running the tests'
        dotnet test --solution (Join-Path $work 'EternalWars.sln')
        if ($LASTEXITCODE -ne 0) { throw 'Tests failed: no release built.' }
    }

    Step 'Preparing the Godot project'
    & (Join-Path $work 'tools/link-shared-assets.ps1') | Out-Null
    if (-not (Test-Path (Join-Path $app 'export_presets.cfg'))) {
        # A commit from before the preset was added: export it with today's preset.
        Copy-Item (Join-Path $root 'src/Apps/EternalWars.Game/export_presets.cfg') $app
    }

    # Godot's .NET export insists on <assembly name>.sln beside project.godot; the repo has one solution at its root.
    Push-Location $app
    try {
        dotnet new sln -n EternalWars.Game --format sln | Out-Null
        dotnet sln EternalWars.Game.sln add EternalWars.Game.csproj | Out-Null
    }
    finally { Pop-Location }

    # Cached scenes embed texture UIDs. The working checkout can have different
    # .import files even when the source paths and model bytes match this ref.
    New-Item -ItemType Directory -Force $logs | Out-Null
    $projects = @('Game')
    if ($Smoke) { $projects += 'MapEditor', 'Harness2D' }
    foreach ($project in $projects) {
        Step "Importing assets for $project"
        $projectPath = Join-Path $work "src/Apps/EternalWars.$project"
        $logName = if ($project -eq 'Game') { 'import.log' } else { "import-$project.log" }
        $importLog = Join-Path $logs $logName
        & $Godot --headless --path $projectPath --import *> $importLog
        if ($LASTEXITCODE -ne 0 -or (Select-String -Quiet -Path $importLog -Pattern '^(?:SCRIPT )?ERROR:|invalid UID:')) {
            throw "Asset import failed: see $importLog"
        }
    }

    if ($Smoke) {
        Step 'Running the smoke suite'
        & (Join-Path $work 'tools/smoke-godot.ps1') -Godot $Godot -Out (Join-Path $Out "$name-shots") # throws when a scenario fails
    }

    Step "Exporting to $target"
    if (Test-Path $target) { Remove-Item $target -Recurse -Force }
    New-Item -ItemType Directory -Force $target | Out-Null
    $exportLog = Join-Path $logs 'export.log'
    & $Godot --headless --path $app --export-release 'Windows Desktop' (Join-Path $target 'EternalWars.exe') *> $exportLog
    # Godot exits 0 even when the C# publish fails, so the log decides.
    $errors = Select-String -Path $exportLog -Pattern '^ERROR|SCRIPT ERROR|invalid UID:' | Select-Object -First 10
    $parts = 'EternalWars.exe', 'EternalWars.pck', 'data_EternalWars.Game_windows_x86_64'
    if ($errors -or ($parts | Where-Object { -not (Test-Path (Join-Path $target $_)) })) {
        $errors | ForEach-Object { Write-Host $_.Line -ForegroundColor Red }
        throw "Export failed: see $exportLog"
    }

    Step 'Starting the exported game'
    $check = Join-Path $logs 'launch'
    New-Item -ItemType Directory -Force (Join-Path $check 'saves') | Out-Null
    $runLog = Join-Path $check 'run.log'
    $launch = Start-Process (Join-Path $target 'EternalWars.exe') -Wait -PassThru -WindowStyle Hidden -ArgumentList @(
        '--log-file', "`"$runLog`"", '--write-movie', "`"$(Join-Path $check 'frame.png')`"", '--fixed-fps', '10', '--quit-after', '60', '--audio-driver', 'Dummy',
        '--', '--new-game', '--autoinput=3:key:Enter', '--seed=1', "`"--settings=$(Join-Path $check 'settings.json')`"", "`"--saves=$(Join-Path $check 'saves')`"")
    $problems = Select-String -Path $runLog -Pattern '^ERROR|SCRIPT ERROR|Unhandled exception|invalid UID:' | Select-Object -First 10
    if ($launch.ExitCode -ne 0 -or $problems) {
        $problems | ForEach-Object { Write-Host $_.Line -ForegroundColor Red }
        throw "The exported game did not start cleanly (exit $($launch.ExitCode)): see $runLog"
    }

    $lastFrame = Get-ChildItem $check -Filter 'frame*.png' | Sort-Object Name | Select-Object -Last 1

    if (-not $NoZip) {
        Step 'Zipping'
        $zip = "$target.zip"
        if (Test-Path $zip) { Remove-Item $zip -Force }
        & $tar -a -c -f $zip -C $target .
        if ($LASTEXITCODE -ne 0) { throw 'Zipping failed.' }
    }
}
finally {
    if (-not $KeepWorktree) {
        git -C $root worktree remove --force $work 2>$null
        if (Test-Path $work) { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue }
        git -C $root worktree prune
    }
    else {
        Write-Host "Worktree kept at $work"
    }
}

# Only a build that got this far replaces the earlier ones: a failed build leaves them all in place.
if (-not $KeepOld) {
    $current = $name, "$name.zip", "$name-logs", "$name-shots"
    $old = @(Get-ChildItem $Out -Filter 'EternalWars-windows-x64-*' | Where-Object { $_.Name -notin $current })
    if ($old) {
        Step 'Removing earlier releases'
        foreach ($item in $old) {
            Remove-Item $item.FullName -Recurse -Force
            Write-Host "removed $($item.Name)"
        }
    }
}

Step 'Done'
Write-Host "Commit     $sha ($Ref)"
Write-Host "Folder     $target ($([math]::Round(((Get-ChildItem $target -Recurse -File | Measure-Object Length -Sum).Sum) / 1MB)) MB)"
if (-not $NoZip) { Write-Host "Zip        $target.zip ($([math]::Round((Get-Item "$target.zip").Length / 1MB)) MB)" }
Write-Host "Last frame $($lastFrame.FullName)"
Write-Host "Logs       $logs"
