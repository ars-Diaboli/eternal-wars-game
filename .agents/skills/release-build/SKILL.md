---
name: release-build
description: Runs the test suite and assembles a Windows release build of Eternal Wars (Godot .NET export, launch check, zip) with tools/build-release.ps1. Use it whenever someone asks for a release, a release build, a build to share or hand to testers, an exported/standalone game, an .exe or a zip of the game, or "ship"/"package" the game, even if they don't mention tests or Godot export.
---

# Release build

`tools/build-release.ps1` does the whole job; your part is choosing what to build, running it, and reading its result.
The script runs `dotnet test`, exports `EternalWars.Game` with the "Windows Desktop" preset
(`src/Apps/EternalWars.Game/export_presets.cfg`), starts the exported game into a new game to confirm it runs, and zips it.

## 1. Choose the commit

The script builds a commit (`-Ref`, default `HEAD`) in a temporary git worktree, never the working tree. Uncommitted changes
are therefore not in the release. This is deliberate: another session may be working in the same checkout, and the export would
otherwise rewrite hundreds of `.import` files there.

Run `git status --short` first. If there are uncommitted changes the user probably expects in the build (their own feature
work), tell them they will be left out and ask whether to commit first or build anyway. Pass a branch or tag with `-Ref` when they
name one.

## 2. Find Godot

The script needs the Godot .NET **console** executable of the version in `project.godot`/the csproj SDK (Godot 4.8, SDK 4.8.0): `-Godot <path>`
or `$env:GODOT`. If neither is known, look in your memory notes for the editor's folder; ask the user only if it isn't there.

The export templates for that exact version must be in `%APPDATA%\Godot\export_templates\<version>.stable.mono\`. If they
are missing the script stops and says so. Rerun it with `-InstallTemplates`, which downloads the official templates (about 1.2 GB,
a few minutes) and verifies the pinned SHA-512 before installing the Windows ones. Mention the download size to the user when you do this.

## 3. Run it

It takes several minutes (tests, asset import, C# publish, export, a short launch, zip), so run it in the background with a
long timeout and wait for the completion notification instead of polling:

```
pwsh -NoProfile -File ./tools/build-release.ps1 -Godot "<console exe>" [-Ref <ref>] [-Smoke] [-InstallTemplates]
```

Options:
- `-Smoke`: also runs the Godot smoke suite on the commit. Use it when the user asks for a fully verified build; it adds a lot of time.
- `-SkipTests`: only when the user asks, or right after the tests passed on the same commit.
- `-KeepWorktree`: keeps the temporary checkout for investigating a failed export.
- `-NoZip`: skips the zip and keeps only the folder.
- `-KeepOld`: keeps the earlier releases. Without it, a successful build deletes every other `EternalWars-windows-x64-*`
  folder, zip, `-logs` and `-shots` in `build/release/`, so only the latest release is left. A failed build deletes nothing.
  Pass it when the user wants to keep or compare an earlier build.

## 4. When it fails

- **Tests fail.** Show the failing tests. `LobbyTests` LAN discovery can fail during a full run on a busy machine and pass when
  run alone (`dotnet test --solution EternalWars.sln --filter-class *LobbyTests*`). Check this before calling it a real failure;
  if it is the flake, rerun the build. Do not "fix" a real failure just to get a release out: report it.
- **Export fails.** Read `export.log` in `build/release/<name>-logs/`. Godot exits 0 even when the C# publish fails, which is why
  the script reads the log. Restore requires the locked dependencies and a reachable NuGet audit feed. Check the feed and retry if it is unavailable.
- **Launch check fails.** Read `launch/run.log` there, and look at the last `launch/frame*.png`.

## 5. Report

Give the user:
- the commit;
- the zip path and size, and the folder (`build/release/EternalWars-windows-x64-<sha>/`; the game is `EternalWars.exe` with
  `EternalWars.pck` and the `data_…` folder beside it, so all three must ship together);
- the test result;
- whether the smoke suite ran.

Say which earlier releases the build removed (its "removed …" lines), if any.

Look at the last launch frame (Read the PNG) and say what it shows: the adventure map with the HUD is expected.
`build/` is ignored by git, so nothing needs committing.
