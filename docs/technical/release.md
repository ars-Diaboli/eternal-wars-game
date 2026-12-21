# Release

[Guide index](development.md)

## Release build
`./tools/build-release.ps1 -Godot <Godot .NET console exe> [-Ref <commit|branch|tag>] [-Smoke] [-SkipTests] [-InstallTemplates] [-KeepWorktree] [-NoZip] [-KeepOld]`
makes a Windows x64 release of the game from a commit (`HEAD` by default), never from the working tree: uncommitted changes are not in it.
It checks the commit out into a temporary git worktree, runs `dotnet test` (with `-Smoke` the smoke suite too), exports `EternalWars.Game`
with the "Windows Desktop" preset in its `export_presets.cfg`, starts the exported game into a new game and fails on an error in its log,
and zips it: `build/release/EternalWars-windows-x64-<sha>/` and `.zip`, the logs and the launch's frames in `<name>-logs/`. A successful build
deletes the earlier releases there, so only the latest is left (`-KeepOld` keeps them; a failed build deletes nothing). Ship
`EternalWars.exe`, `EternalWars.pck` and the `data_EternalWars.Game_windows_x86_64` folder together. The Godot .NET export templates
of the editor's exact version must be installed (`%APPDATA%\Godot\export_templates\<version>.stable.mono\`); `-InstallTemplates`
downloads them (about 1.2 GB) and verifies the archive against the reviewed SHA-512 before extraction.
The `release-build` skill uses this script. Release builds require the same locked restore and dependency audit as CI.
