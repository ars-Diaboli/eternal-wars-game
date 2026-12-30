#!/usr/bin/env pwsh
# Smoke test of the Godot apps: runs each app with scripted input (AutoInput) under Godot's Movie Maker,
# saves the frames as pictures for a visual check and fails if Godot or C# reports an error.
#
#   ./tools/smoke-godot.ps1 -Godot "C:\path\Godot_v4.8-stable_mono_win64_console.exe"
#
# Needs a GPU/display (Movie Maker renders for real). Builds the solution first. Frames go to .shots/<scenario>/:
# frame.avi and its frames as frame00000000.jpg, …; with -Png lossless frame00000000.png, … instead.
# Scenarios run side by side (-Jobs); the apps' windows take no focus under Movie Maker (no_focus.movie in project.godot).
# Game click coordinates and material review crops assume 1600x900. An empty Resolution uses the app's startup size.

param(
    [string]$Godot = $env:GODOT,
    [string]$Out = (Join-Path (Split-Path -Parent $PSScriptRoot) '.shots'),
    # Run only the scenarios whose name matches this wildcard (e.g. 'game-*'), or one of several separated by commas ('game-town-*,editor-minimap').
    [string]$Only = '*',
    # Reduced Low game coverage. Use -GpuIndex to select the adapter.
    [switch]$Integrated,
    # How many scenarios run at the same time (each is its own Godot process with its own settings and saves).
    [int]$Jobs = [Math]::Max(1, [Math]::Min(8, [int]([Environment]::ProcessorCount / 2))),
    # A stalled Movie Maker must not hold its worker and the resolution group's override.cfg forever.
    [ValidateRange(1, 2147483)]
    [int]$TimeoutSeconds = 300,
    # Skip the build (the solution is built already).
    [switch]$NoBuild,
    # Lossless PNG frames instead of JPEG ones: several times slower (compressing the PNGs takes most of a run), for comparing frames exactly.
    [switch]$Png,
    # Every scenario plays with this seed instead of its own (to look for a failure under other battles).
    [Nullable[ulong]]$Seed,
    # Play the apps' sound. Without it every scenario runs silent (Godot's Dummy audio driver), so several side by side make no noise.
    [switch]$Sound,
    # Pin a driver or adapter when reproducing display and swap-chain errors.
    [ValidateRange(0, 31)][int]$GpuIndex,
    [ValidateSet('vulkan','d3d12')][string]$RenderingDriver,
    # Return scenario definitions without building, writing fixtures or starting Godot.
    [switch]$List
)

$ErrorActionPreference = 'Stop'
if ($Integrated) {
    if (!$PSBoundParameters.ContainsKey('Only')) { $Only = 'game-flags-low,game-siege-low' }
    if (!$PSBoundParameters.ContainsKey('Jobs')) { $Jobs = 1 }
}
$adapter = @()
if ($PSBoundParameters.ContainsKey('GpuIndex')) { $adapter += @('--gpu-index', "$GpuIndex") }
if ($RenderingDriver) { $adapter += @('--rendering-driver', $RenderingDriver.ToLowerInvariant()) }
$root = Split-Path -Parent $PSScriptRoot
if (!$List) {
    if (-not $Godot -or -not (Test-Path $Godot)) {
        throw 'Pass -Godot <path to the Godot .NET console executable> or set $env:GODOT.'
    }

    & (Join-Path $PSScriptRoot 'link-shared-assets.ps1') | Out-Null
    if (-not $NoBuild) {
        dotnet build (Join-Path $root 'EternalWars.sln') --nologo -v quiet
        if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    }
}
$exchangeMap = Join-Path $PSScriptRoot 'smoke/exchange.ewmap.json'
$heroScreenMap = Join-Path $PSScriptRoot 'smoke/hero-screen.ewmap.json'
$battleMap = Join-Path $PSScriptRoot 'smoke/battle.ewmap.json'
$fogMemoryMap = Join-Path $PSScriptRoot 'smoke/fog-memory.ewmap.json'
$townsMap = Join-Path $PSScriptRoot 'smoke/towns.ewmap.json'
$roadsMap = Join-Path $PSScriptRoot 'smoke/roads.ewmap.json'
$coastsMap = Join-Path $PSScriptRoot 'smoke/coasts.ewmap.json'
$pickupsMap = Join-Path $PSScriptRoot 'smoke/pickups.ewmap.json'
$sceneryMap = Join-Path $PSScriptRoot 'smoke/scenery-models.ewmap.json'
$materialsMap = Join-Path $PSScriptRoot 'smoke/materials.ewmap.json'
$natureMap = Join-Path $PSScriptRoot 'smoke/nature.ewmap.json'
$villageMap = Join-Path $PSScriptRoot 'smoke/village.ewmap.json'
$fellsMap = Join-Path $PSScriptRoot 'smoke/fells.ewmap.json'
$shoresMap = Join-Path $PSScriptRoot 'smoke/shores.ewmap.json'
$ridgesMap = Join-Path $PSScriptRoot 'smoke/ridges.ewmap.json'
$townExchangeMap = Join-Path $PSScriptRoot 'smoke/town-exchange.ewmap.json'
$townLayoutsMap = Join-Path $PSScriptRoot 'smoke/town-layouts.ewmap.json'
$townStatesMap = Join-Path $PSScriptRoot 'smoke/town-states.ewmap.json'
$siegeMap = Join-Path $PSScriptRoot 'smoke/siege.ewmap.json'
$caravanMap = Join-Path $PSScriptRoot 'smoke/caravan.ewmap.json'
$townServicesMap = Join-Path $PSScriptRoot 'smoke/town-services.ewmap.json'
$questsMap = Join-Path $PSScriptRoot 'smoke/quests.ewmap.json'
$turnStartMap = Join-Path $PSScriptRoot 'smoke/turn-start.ewmap.json'
$placeholdersMap = Join-Path $PSScriptRoot 'smoke/placeholders.ewmap.json'
$uniqueMap = Join-Path $PSScriptRoot 'smoke/unique-buildings.ewmap.json'
$sitesMap = Join-Path $PSScriptRoot 'smoke/sites.ewmap.json'
$servicesMap = Join-Path $PSScriptRoot 'smoke/services.ewmap.json'
$gatesMap = Join-Path $PSScriptRoot 'smoke/gates.ewmap.json'
$grailMap = Join-Path $PSScriptRoot 'smoke/grail.ewmap.json'
$magicMap = Join-Path $PSScriptRoot 'smoke/magic.ewmap.json'
$necromancyMap = Join-Path $PSScriptRoot 'smoke/necromancy.ewmap.json'
$siegeMagicMap = Join-Path $PSScriptRoot 'smoke/siege-magic.ewmap.json'
$spellsMap = Join-Path $PSScriptRoot 'smoke/spells.ewmap.json'
$arenaMap = Join-Path $PSScriptRoot 'smoke/arena.ewmap.json'
# Made by the simulator, side by side: a map generated from the v7 connection options (ADR-112: garrison, border guard and gate with
# keymasters, portal, optional connection); the shipped two-player map (ADR-114) as a file, for the game and the editor; a short computer
# game with a battle (the sim's demo record), for the replay viewer (ADR-164).
if (!$List) {
    New-Item -ItemType Directory -Force $Out | Out-Null
    $Out = (Resolve-Path $Out).Path
}
$connectionsMap = Join-Path $Out 'connections.ewmap.json'
$emberMap = Join-Path $Out 'ember.ewmap.json'
$replayFile = Join-Path $Out 'smoke.ewreplay.json'
$computerReplayFile = Join-Path $Out 'smoke-computer.ewreplay.json'
$sim = Join-Path $PSScriptRoot 'EternalWars.Tools.Sim'
if (!$List) {
    $simFailed = @(
        @{ What = 'Generating the connections map'; Args = @('generate', (Join-Path $PSScriptRoot 'smoke/connections.ewtemplate.json'), '--out', $connectionsMap, '--seed', '1') },
        @{ What = 'Exporting Ember March'; Args = @('export', 'ember', '--out', $emberMap) },
        @{ What = 'Recording the replay'; Args = @('record', $replayFile, '--days', '4') },
        @{ What = 'Recording the replay with a computer player'; Args = @('record', $computerReplayFile, '--days', '4', '--computer') }
    ) | ForEach-Object -Parallel {
        $simArgs = $_.Args
        dotnet run --project $using:sim --no-build -- @simArgs | Out-Null
        if ($LASTEXITCODE -ne 0) { $_.What }
    }
    if ($simFailed) { throw "$($simFailed -join ', ') failed." }
}
# Two Towns with an early objective for the results and replay actions. Keep the fixture and all records in this run.
$victoryMap = Join-Path $Out 'victory.ewmap.json'
$defeatMap = Join-Path $Out 'defeat.ewmap.json'
if (!$List) {
    $resultMap = Get-Content -Raw -LiteralPath $townsMap | ConvertFrom-Json -AsHashtable
    $resultMap.rules = @{ victory = @(@{ kind = 'SurviveUntilDay'; player = 0; day = 2 }) }
    $resultMap | ConvertTo-Json -Depth 50 | Set-Content -LiteralPath $victoryMap
    $resultMap.players[1].isHuman = $false
    $resultMap.rules.victory[0].player = 1
    $resultMap | ConvertTo-Json -Depth 50 | Set-Content -LiteralPath $defeatMap
}

# Leave gaps in both quick recruitment rows and a built but depleted Griffin dwelling.
$sparseTownMap = Join-Path $Out 'sparse-town.ewmap.json'
$fullTownMap = Join-Path $Out 'seven-dwellings.ewmap.json'
if (!$List) {
    $layouts = Get-Content -Raw -LiteralPath $townsMap | ConvertFrom-Json -AsHashtable
    $haven = $layouts.objects | Where-Object { $_.name -eq 'Castlebridge' }
    $haven.buildings.tavern = 2
    $haven.buildings['town-hall'] = 3
    $haven.dwellings = @{ 'haven.footman' = 1; 'haven.archer' = 1; 'haven.griffin' = 1; 'haven.lancer' = 1 }
    $haven.available = @{ 'haven.footman' = 18; 'haven.archer' = 10; 'haven.lancer' = 3 }
    $layouts | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath $sparseTownMap
    $haven.dwellings['haven.pikeman'] = 1
    $haven.dwellings['haven.monk'] = 1
    $haven.dwellings['haven.radiant-spirit'] = 1
    $layouts | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath $fullTownMap
}

# Compare matching layouts with upgraded dwellings and with the other tier-two and tier-four lines.
$upgradedTownMap = Join-Path $Out 'upgraded-towns.ewmap.json'
$alternateTownMap = Join-Path $Out 'alternate-towns.ewmap.json'
if (!$List) {
    $upgrades = Get-Content -Raw -LiteralPath $townLayoutsMap | ConvertFrom-Json -AsHashtable
    $towns = $upgrades.objects | Where-Object { $_.kind -eq 'town' -and $_.owner -eq 0 }
    foreach ($town in $towns) {
        foreach ($line in @($town.dwellings.Keys)) { $town.dwellings[$line] = 2 }
    }
    $upgrades | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath $upgradedTownMap
    $lines = Import-Csv (Join-Path $root 'src/Core/data/creatures.csv') | Where-Object upgrade
    foreach ($town in $towns) {
        foreach ($tier in 2, 4) {
            $choices = $lines | Where-Object { "town.$($_.town)" -eq $town.definition -and $_.tier -eq $tier }
            $built, $other = $choices | Sort-Object { !$town.dwellings.Contains($_.id) }
            if (!$town.dwellings.Contains($built.id) -or $town.dwellings.Contains($other.id)) {
                throw "Expected one chosen dwelling at tier $tier in $($town.name)"
            }
            $town.dwellings.Remove($built.id)
            $town.dwellings[$other.id] = 2
        }
    }
    $upgrades | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath $alternateTownMap
}

# Exercise the same gate at each fort level without maintaining copies of Stonewatch.
$fortMap = Join-Path $Out 'fort.ewmap.json'
$citadelMap = Join-Path $Out 'citadel.ewmap.json'
if (!$List) {
    $stonewatch = Get-Content -Raw -LiteralPath $siegeMap | ConvertFrom-Json -AsHashtable
    $town = $stonewatch.objects | Where-Object { $_.definition -eq 'town.haven' }
    $town.buildings.fort = 1
    $stonewatch | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath $fortMap
    $town.buildings.fort = 2
    $stonewatch | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath $citadelMap
}

$scenarios = @(
    @{ Name = 'harness-guard-battle'; App = 'EternalWars.Harness2D'; Frames = 45
       Input = '5:click:133,263;12:click:133,263;19:expect:Choice required;20:click:@Fight;23:expect:Confirm  ·  Fight;24:press:Confirm;28:click:@Quick combat;35:key:Q' },
    # A route and a walk, then a week of turns through "End turn" (two human seats, 14 clicks): the new week's notice and its event next
    # to the date (ADR-084).
    @{ Name = 'game-route-and-move'; App = 'EternalWars.Game'; Frames = 150
       Input = (@('3:key:Enter', '10:click:960,520', '25:click:960,520') + (0..13 | ForEach-Object { "$(60 + 6 * $_):press:End turn;$(64 + 6 * $_):key:Enter" })) -join ';' },
    # Two own heroes meet (ADR-153, ADR-407): Orrin's blade picked and clicked onto Valeska's axe (hers goes to her backpack), his Iron Band
    # dragged into her backpack, her griffins picked and clicked onto an empty slot; Escape ends the exchange, then the gate.
    @{ Name = 'game-exchange-and-gate'; App = 'EternalWars.Game'; Frames = 72; Map = $exchangeMap
       Input = '3:key:Enter;10:key:Right;16:click:@Rusted Blade;19:click:@Centaur''s Axe;22:drag:@Iron Band>978,474;28:click:@2 | Griffin;31:click:@—;36:key:Escape;42:click:960,557;48:click:960,557' },
    # Artifact drag and drop (ADR-162, ADR-407): in the exchange Orrin's blade onto Valeska's axe (hers goes to her backpack), his Iron Band from
    # his backpack onto his ring place, her axe onto his empty weapon place; on his hero screen the band back into the backpack and the axe too.
    @{ Name = 'game-artifact-drag'; App = 'EternalWars.Game'; Frames = 62; Map = $exchangeMap
       Input = '3:key:Enter;10:key:Right;16:drag:@Rusted Blade>@Centaur''s Axe;24:drag:@Iron Band>@Ring: —;30:drag:@Centaur''s Axe>@Weapon: —;36:key:Escape;40:key:H;46:drag:@Iron Band>@Backpack: —;52:drag:@Centaur''s Axe>@Backpack: —' },
    # Information windows (ADR-154): right-click Orrin on the map, a click closes it; on the hero screen right-click his footmen, then his blade
    # (the second right click opens the next window), Escape closes it, then the Iron Band in his backpack; Escape closes it and the screen.
    # Touch (ADR-190): a finger held still on the hero opens its information window, which stays open when lifted; a tap closes it.
    @{ Name = 'game-info-windows'; App = 'EternalWars.Game'; Frames = 112; Map = $exchangeMap
       Input = '3:key:Enter;10:rclick:800,445;16:click:1500,850;20:key:H;24:rclick:@10 | Footman;28:rclick:@Rusted Blade;32:key:Escape;36:rclick:@Iron Band;42:key:Escape;46:key:Escape;52:touch:800,445,45;106:touch:400,300' },
    # A pinned sheet stays up while picking a stack. Menu and controller inspection use that stack's own anchor.
    @{ Name = 'game-info-pin-720p'; App = 'EternalWars.Game'; Frames = 73; Map = $heroScreenMap; Resolution = '1280x720'; Seed = 405099357
       Input = '3:key:Enter;10:key:H;16:rclick:@10 | Footman;21:expect:Count: 10;22:click:@Keep open;26:click:@10 | Footman;30:expect:Pinned;31:key:Escape;35:key:Menu;40:choose:Information;45:expect:Count: 10;46:key:Escape;51:rclick:@Cape of Conjuring;56:expect:Keep open;58:key:Escape;62:key:H;67:rclick:422,620;70:expect:Count: 10' },
    # An arena map against the computer (ADR-097, ADR-159): Blue ends day 1, Red prepares, day 2's battle opens by itself at the combat place;
    # quick combat, the result screen (not ranked), then "Play again" starts the map anew.
    @{ Name = 'game-arena'; App = 'EternalWars.Game'; Frames = 110; Map = $arenaMap
       Input = '3:key:Enter;8:press:End turn;12:key:Enter;50:key:Q;75:key:Enter;85:press:Play again' },
    # A shipped arena map from the new-game screen's Arenas tab (ADR-180, ADR-201): Four Banners, two against two with random towns; start,
    # then end day 1 and the computer players prepare (a battle of theirs in Blue's sight shows its report; day 2 and the result are the game-arena scenario's).
    @{ Name = 'game-arena-shipped'; App = 'EternalWars.Game'; Frames = 60
       Input = '4:press:All maps;6:choose:Arenas;8:click:@Four Banners;12:click:@Start;30:press:End turn;34:key:Enter' },
    # Step next to a savage monster: the 3D battle scene opens; wait, defend, a click on the field, quick combat, leave.
    @{ Name = 'game-battle-3d'; App = 'EternalWars.Game'; Frames = 80; Map = $battleMap
       Input = '3:key:Enter;10:key:Right;30:key:W;40:key:D;48:click:944,477;58:key:Q;68:key:Enter' },
    @{ Name = 'game-battle-missing-art'; App = 'EternalWars.Game'; Frames = 48; Map = $battleMap; Seed = 42
       Args = @('--battle-missing-guards'); ExpectedLog = 'Battle actor: inferno.imp fallback'
       Input = '3:key:Enter;10:key:Right;30:key:D' },
    @{ Name = 'game-battle-grid-only'; App = 'EternalWars.Game'; Frames = 38; Map = $battleMap; Seed = 42
       Settings = '{"interface":{"battleGrid":true,"battleReach":false}}'
       Input = '3:key:Enter;10:key:Right' },
    # Move from speed to grid, toggle it, then cancel. Wait must reach the field again.
    @{ Name = 'game-battle-pad'; App = 'EternalWars.Game'; Frames = 58; Map = $battleMap; Seed = 42
       ExpectedLog = 'Footman waits.'
       Input = '3:key:Enter;10:key:Right;27:click:@Combat settings;31:expect:Battle animations;34:joy:DpadDown;36:expect-focus:Show the battlefield grid;38:joy:A;40:key:F10;43:expect:Main menu;44:joy:B;47:expect-focus:Show the battlefield grid;48:joy:B;50:expect-focus:Combat settings;51:key:W' },
    # Wrap at both ends of settings, return to its opener, then wait. F10 shields the next unit from A.
    @{ Name = 'game-battle-pad-720p'; App = 'EternalWars.Game'; Frames = 128; Resolution = '1280x720'; Map = $battleMap; Seed = 42
       ExpectedLog = 'Footman waits.'
       Input = '3:key:Enter;10:key:Right;25:joy:DpadDown;28:expect-focus:Combat settings;30:joy:A;34:expect-focus:Normal;36:joy:DpadUp;39:expect-focus:Highlight cells;41:joy:DpadDown;44:expect-focus:Normal;46:joy:DpadDown;49:expect-focus:Show the battlefield grid;51:joy:A;55:joy:B;58:expect-focus:Combat settings;60:joy:DpadLeft;63:expect-focus:Quick combat;65:joy:DpadLeft;68:expect-focus:Defend;70:joy:DpadLeft;73:expect-focus:Wait;75:joy:A;81:expect:Archer to act;83:key:F10;87:expect:Main menu;89:joy:A;92:joy:B;95:expect:Archer to act;97:joy:DpadUp;100:expect-focus:Combat settings;102:joy:DpadLeft;105:expect-focus:Quick combat;107:joy:A;115:expect:Losses;117:joy:B;124:expect:End turn' },
    @{ Name = 'game-battle-reach-only'; App = 'EternalWars.Game'; Frames = 38; Map = $battleMap; Seed = 42
       Settings = '{"interface":{"battleGrid":false,"battleReach":true}}'
       Input = '3:key:Enter;10:key:Right' },
    # Compare the stars left of the hero over hidden ground and past the cliff during rotation (21) and at rest (41).
    @{ Name = 'game-fog-stars'; App = 'EternalWars.Game'; Frames = 42; Fps = 30; Seed = 42; Map = $pickupsMap
       Settings = '{"interface":{"graphics":"High","scaling":"Fixed"}}'
       Input = '3:key:Enter;8:key:Tab;12:expect:End turn;14:hold:E,10,camera' },
    # A shot's penalty beside the cursor (ADR-553), the cursor drawn into the frames (--show-cursor): the step into the imps opens the battle,
    # the footmen wait; the pointer over each imp stack in turn while the archers act shows the bow with the share of its damage the shot
    # keeps on the cursor's badge (5/8 past the boulders, 3/8 and 1/2 with the broken arrow behind the rock).
    @{ Name = 'game-shot-factor'; App = 'EternalWars.Game'; Frames = 70; Map = $battleMap; Args = @('--show-cursor')
       Input = '3:key:Enter;10:key:Right;30:key:W;38:move:1159,151;44:move:1180,220;50:move:1205,293;56:move:1229,377;62:move:1249,473' },
    # At travel zoom the upper left of Geometry Grove should show stars at frame 22 and ground cover by frame 56.
    @{ Name = 'game-fog-grove'; App = 'EternalWars.Game'; Frames = 72; Fps = 30; Seed = 42; Map = (Join-Path $PSScriptRoot 'smoke/geometry-grove.ewmap.json')
       Args = @('--player=1', '--others=off', '--reveal')
       Input = '6:expect:End turn' },
    # Skip the loading fade and zoom out as the fog opens. Watch for bright plants ahead of the terrain.
    @{ Name = 'game-fog-reveal'; App = 'EternalWars.Game'; Frames = 48; Fps = 30; Map = $natureMap
       Settings = '{"interface":{"transitions":"Instant"}}'
       Input = '3:key:Enter;6:expect:End turn;7:wheel:down,11,800,400' },
    # Choose Refog and walk Orrin five steps east and back. Red's Sandro clears the imps out of Blue's sight.
    # Blue sees "Imp" without a count both in sight and in memory (ADR-541). Rediscovery removes the caption.
    @{ Name = 'game-fog-memory'; App = 'EternalWars.Game'; Frames = 265; Map = $fogMemoryMap
       Settings = '{"interface":{"showObjectLabels":true}}'
       Input = (@('2:click:@Details', '5:click:@Permanent reveal', '8:choose:Refog', '11:move:1384,744', '12:press:Start', '16:expect:End turn') + (0..4 | ForEach-Object { "$(18 + 5 * $_):key:Right" }) +
           @('40:expect3d:Imp', '40:expect-no3d:Imp ×9') +
           (0..4 | ForEach-Object { "$(44 + 5 * $_):key:Left" }) + @('70:press:End turn', '74:key:Enter') + (0..7 | ForEach-Object { "$(84 + 5 * $_):key:Left" }) +
           @('150:key:Q', '162:key:Enter', '170:press:End turn', '174:key:Enter', '186:hold:D,8', '198:expect3d:Imp', '198:expect-no3d:Imp ×9') +
           (0..9 | ForEach-Object { "$(202 + 5 * $_):key:Right" }) + @('254:expect-no3d:Imp', '254:expect-no3d:Imp ×9')) -join ';' },
    # Leave the sawmill behind, then hover the remembered site: the status bar gives the day it was last seen (ADR-755), without a card.
    @{ Name = 'game-fog-sites'; App = 'EternalWars.Game'; Frames = 72; Map = (Join-Path $PSScriptRoot 'smoke/landmarks.ewmap.json')
       Input = (@('2:click:@Details', '5:click:@Permanent reveal', '8:choose:Refog', '11:move:1384,744', '12:press:Start', '18:expect:End turn') +
           (0..5 | ForEach-Object { "$(20 + 5 * $_):key:Down" }) + @('58:move:682,327', '66:expect:Last seen on Day 1')) -join ';' },
    # Fog memory in the editor, which has no viewer: the imps' figure and their caption with the count, "Imp ×9" (ADR-541).
    @{ Name = 'editor-fog-memory'; App = 'EternalWars.MapEditor'; Frames = 20; Map = $fogMemoryMap; Input = '10:wheel:up,2,960,450' },
    # The battle camera's zoom: the step into the monster opens the battle; the wheel zooms in to its nearest, then out to its farthest.
    @{ Name = 'game-battle-zoom'; App = 'EternalWars.Game'; Frames = 50; Map = $battleMap
       Input = '3:key:Enter;10:key:Right;28:wheel:up,6,960,600;36:wheel:down,12,960,600;44:wheel:up,2,960,600' },
    # The adventure map's camera (ADR-022) on Ember March: E held turns it to its 45° stop, the wheel zooms in, W and A pan by the turned view,
    # the wheel zooms out to its farthest, S and D pan (Q opens the quest log in the game, so only E turns here).
    @{ Name = 'game-map-camera'; App = 'EternalWars.Game'; Frames = 125; Map = $emberMap
       Input = '3:key:Enter;10:hold:E,36;50:wheel:up,4,960,520;56:hold:W,12;70:hold:A,10;84:wheel:down,30,960,520;96:hold:S,10;110:hold:D,8' },
    # Clean view, cinematic bookmark and orbit. End turn and a map click must not act in capture.
    # Restore the original camera, save a clean PNG and compare the same shot with depth of field off.
    @{ Name = 'game-map-capture'; App = 'EternalWars.Game'; Frames = 112; Map = $townsMap; Args = @('--light-day=7')
       Input = '3:key:Enter;11:wheel:up,5,800,400;18:key:F11;21:key:Z;23:click:742,405;27:key:F8;30:key:Ctrl+Key1;32:key:F7;55:key:F12;74:key:Key1;78:key:Escape;81:key:F12;85:key:F10;88:click:@Graphics;91:wheel:down,14,570,435;95:click:@Cinematic depth of field (F8);98:press:Apply;101:key:Escape;104:key:F8;109:key:Escape' },
    # Click the mine, then drag two pixels within the hero's tile and two across its edge. Both should move the
    # view and outline equally. Drag towards the fog, then hover back over the hero without moving the view.
    @{ Name = 'game-minimap'; App = 'EternalWars.Game'; Frames = 36; Map = $emberMap
       Input = '3:key:Enter;10:click:1370,140;16:drag:1384,73,1386,73;20:drag:1386,73,1388,73;24:drag:1388,73,1436,103;30:move:1384,73' },
    # Auto combat (ADR-090): the menu sets "Ask before each battle", the step into the monster asks, Auto combat shows the outcome, Accept
    # returns to the map without a second result screen. The question waits until the imps' first moves have played.
    @{ Name = 'game-auto-combat'; App = 'EternalWars.Game'; Frames = 85; Map = $battleMap
       Input = '3:key:Enter;8:key:F10;10:click:@Battle;13:click:@Off;16:choose:Ask before each battle;19:key:Escape;24:key:Right;58:expect:Auto combat only shows a preview;60:click:@Auto combat;68:expect:Auto combat preview;68:expect:Rewards for;70:click:@Accept result;80:expect:End turn' },
    # Preview, resume manual control, inspect battlefield settings, then hand the rest to Quick combat.
    @{ Name = 'game-battle-report-720p'; App = 'EternalWars.Game'; Frames = 100; Map = $battleMap; Resolution = '1280x720'
       Input = '3:key:Enter;8:key:F10;11:click:@Battle;14:expect:Battle animations;15:click:@Normal;18:choose:Instant;21:click:@Off;24:choose:Always;27:key:Escape;32:key:Right;55:expect:Fight manually;56:expect:Attacker;56:expect:Defender;58:click:@Fight manually;62:click:@Combat settings;65:expect:Instant;66:click:@Show the battlefield grid;70:key:Escape;74:key:W;80:key:Q;88:expect:Losses;88:expect:Rewards for;88:expect:experience;94:key:Enter' },
    # Speed settings (ADR-090): the menu sets "Your heroes" to Slow, then the hero walks a route (its steps take twice as long).
    # The side panel (ADR-191): the framed column on the right by default, moved to the left by the "Layout" tab's mirror (ADR-309).
    @{ Name = 'game-map-edge'; App = 'EternalWars.Game'; Frames = 52; Map = $townsMap
       Input = '3:key:Enter;24:key:F10;27:click:@Settings;32:click:@Cliffs and mist;36:choose:Ornamental frame;41:key:Escape' },
    @{ Name = 'game-map-cliffs'; App = 'EternalWars.Game'; Frames = 103; Map = $townsMap
       Input = '3:key:Enter;38:hold:E,14,camera;60:hold:Q,16,camera;79:wheel:down,2,800,400;81:move:1200,680' },
    @{ Name = 'game-cliff-wisps'; App = 'EternalWars.Game'; Frames = 120; Map = $townsMap
       Input = '3:key:Enter;10:hold:Q,14,camera;26:move:1200,680' },
    @{ Name = 'game-map-frame'; App = 'EternalWars.Game'; Frames = 46; Map = $townsMap; Resolution = '1280x720'
       Settings = '{"interface":{"mapEdge":"OrnamentalFrame","fog":"Clouds"}}'
       Input = '3:key:Enter;24:key:F10;27:click:@Settings;32:click:@Reset category;37:key:Escape' },
    # Compare both looks at the same camera. Change the look in play, walk through the ink, then turn and zoom out.
    @{ Name = 'game-fog-looks'; App = 'EternalWars.Game'; Frames = 100; Map = $emberMap
       Settings = '{"interface":{"fog":"Clouds"}}'
       Input = '3:key:Enter;17:key:F10;21:click:@Settings;26:click:@Clouds;31:choose:Parchment;36:key:Escape;52:key:Down;59:key:Down;67:hold:E,12,camera;85:wheel:down,14,800,400' },
    @{ Name = 'game-speed-settings'; App = 'EternalWars.Game'; Frames = 100
       Input = '3:key:Enter;8:key:F10;10:click:@Settings;13:click:@Normal;16:choose:Slow;19:key:Escape;24:click:960,520;30:click:960,520;70:key:F10;72:click:@Layout;75:click:@Minimap on the right;78:choose:Mirrored: minimap on the left;82:key:Escape' },
    # The "Layout" tab (ADR-156, ADR-309): the adventure map mirrored, the battle's timeline at the top (ADR-314); the map's HUD moves at once, then the
    # step into the monster opens the battle with its timeline under the round plate.
    @{ Name = 'game-layout'; App = 'EternalWars.Game'; Frames = 96; Map = $battleMap
       Input = '3:key:Enter;8:key:F10;10:click:@Layout;13:click:@Minimap on the right;16:choose:Mirrored: minimap on the left;20:click:@Bottom;24:choose:Top;28:key:Escape;36:key:Right' },
    # The action buttons (ADR-210), 3×3 in the side panel: Magus' spell book from its button (Escape closes it), then with C (C closes it);
    # the hero screen from its button; the game menu from its button. Bookless selected, the spell book button is disabled.
    @{ Name = 'game-action-buttons'; App = 'EternalWars.Game'; Frames = 62; Map = $magicMap
       Input = '3:key:Enter;8:press:Magus;12:press:Spell book [C];20:key:Escape;24:key:C;31:key:C;36:press:Hero screen;42:key:Escape;46:press:Menu [F10];52:key:Escape;56:press:Bookless' },
    # The adventure HUD's parts (ADR-309) on the towns map: the turn banner, the minimap with its pictograms, the camera's frame and the zoom
    # buttons under it, pressed in and out; the hero list's entry hovered (the selected hero: a name on the status bar, no card, ADR-757); the town list.
    @{ Name = 'game-hud-parts'; App = 'EternalWars.Game'; Frames = 44; Map = $townsMap
       Input = '3:key:Enter;14:move:46,686;22:move:800,450;26:press:Zoom in;30:press:Zoom in;36:press:Zoom out' },
    # The bottom row (ADR-309) on the towns map: Tab selects Orrin (his card and army show), a click plans a route (day colours and tags),
    # Move walks it. At x=488 the square first slot shows 20 Pikemen (the compact strip has Archers here, ADR-653).
    # Escape closes the information window. End turn asks while he can still move,
    # Cancel; Z asks again and Z answers it.
    @{ Name = 'game-bottom-row'; App = 'EternalWars.Game'; Frames = 76; Map = $townsMap
       Input = '3:key:Enter;8:key:Tab;14:click:1100,300;22:press:Move [Space];34:rclick:488,800;37:expect:Count: 20;40:key:Escape;46:press:End turn [Z];52:press:Cancel;58:key:Z;64:key:Z' },
    @{ Name = 'game-ui-scale-125'; App = 'EternalWars.Game'; Frames = 25; MainMenu = $true; Resolution = '1600x900'
       Input = '3:press:Settings;6:click:@Layout;9:click:@100 %;12:choose:125 %;16:expect:Effective UI scale: 125 %;20:press:Apply' },
    @{ Name = 'editor-ui-scale-125'; App = 'EternalWars.MapEditor'; Frames = 32; Resolution = '1600x900'
       Input = '5:key:Ctrl+Comma;10:click:@100 %;14:choose:125 %;18:click:@OK;25:key:Ctrl+Comma;29:expect:125 %' },
    # At 1080p the Layout tab offers 150 % (ADR-672); apply it and inspect the larger HUD on the towns map.
    @{ Name = 'game-ui-scale'; App = 'EternalWars.Game'; Frames = 30; Map = $townsMap; Resolution = '1920x1080'
       Input = '3:key:Enter;8:key:F10;10:click:@Layout;13:click:@100 %;16:choose:150 %;19:key:Escape;24:key:Tab' },
    # At the windowed minimum only 100 % is available in both front ends; the editor starts with a legacy 200 % preference.
    @{ Name = 'game-ui-scale-min'; App = 'EternalWars.Game'; Frames = 26; Map = $townsMap; Resolution = '1280x720'
       Input = '3:key:Enter;8:key:F10;10:click:@Layout;13:click:@100 %;20:key:Escape;23:key:Escape' },
    @{ Name = 'editor-ui-scale-min'; App = 'EternalWars.MapEditor'; Frames = 26; Resolution = '1280x720'; Preferences = 'ui_scale=200'
       Input = '5:key:Ctrl+Comma;10:click:@100 %;20:key:Escape;23:click:@OK' },
    # The turn timer (ADR-091, ADR-225): tick it on the new-game screen and type 1 minute, start, open the hero screen and wait. The warnings come,
    # the turn passes to Red with the full time and the hero screen closes. At 2 frames a second, so the minute takes 120 frames instead of 600.
    @{ Name = 'game-turn-timer'; App = 'EternalWars.Game'; Frames = 140; Fps = 2
       Input = '4:click:@Details;9:click:@Turn timer;12:text:1;14:key:Enter;17:click:@Start;22:key:H' },
    # The screens over the map on the towns map, each opened, closed with Escape, opened again and closed: the town screen (ADR-050) with T,
    # the kingdom overview (ADR-084) with K, the hero screen (ADR-050) with H. Then a garrison hero (ADR-112): step into the own town,
    # "Orrin into the garrison", "Lead Orrin out", close the town screen.
    @{ Name = 'game-town-screen'; App = 'EternalWars.Game'; Frames = 170; Map = $townsMap
       Input = '3:key:Enter;12:key:T;24:key:Escape;30:key:T;40:key:Escape;48:key:K;60:key:Escape;66:key:K;76:key:Escape;84:key:H;96:key:Escape;102:key:H;112:key:Escape;120:key:Up;130:press:Orrin into the garrison;145:press:Lead Orrin out;158:key:Escape' },
    # Kingdom rows keep named resource headers and visible zeroes; clicking a numeric header sorts and reverses it without moving pinned totals.
    @{ Name = 'game-kingdom-table-min'; App = 'EternalWars.Game'; Frames = 32; Map = $townsMap; Resolution = '1280x720'
       Input = '3:key:Enter;8:key:K;12:expect:Source;12:expect:Gold;12:expect:per day;12:expect:0;12:expect:Daily total;12:expect:Stored at providers;15:click:@Gold;18:expect:Gold ↑;20:click:@Gold ↑;23:expect:Gold ↓;25:click:@Gold ↓;28:expect:Gold ↑;30:key:Escape' },
    @{ Name = 'game-kingdom-table-1080'; App = 'EternalWars.Game'; Frames = 32; Map = $townsMap; Resolution = '1920x1080'
       Input = '3:key:Enter;8:key:K;12:expect:Source;12:expect:Gold;12:expect:per day;12:expect:0;12:expect:Daily total;12:expect:Stored at providers;15:click:@Gold;18:expect:Gold ↑;20:click:@Gold ↑;23:expect:Gold ↓;25:click:@Gold ↓;28:expect:Gold ↑;30:key:Escape' },
    # The tavern keeps its one-tavern row limit, names both player columns and toggles numeric ranking sort in both layouts.
    @{ Name = 'game-thieves-table-min'; App = 'EternalWars.Game'; Frames = 54; Map = $townsMap; Resolution = '1280x720'
       Input = '3:key:Enter;12:key:T;24:key:V;32:click:@Thieves'' guild;36:expect:Category;36:expect:Unit;36:expect:Blue (you);36:expect:Towns;39:click:@Blue (you);42:expect:Blue (you) ↑;44:click:@Blue (you) ↑;47:expect:Blue (you) ↓;50:key:Escape;52:key:Escape' },
    @{ Name = 'game-thieves-table-1080'; App = 'EternalWars.Game'; Frames = 54; Map = $townsMap; Resolution = '1920x1080'
       Input = '3:key:Enter;12:key:T;24:key:V;32:click:@Thieves'' guild;36:expect:Category;36:expect:Unit;36:expect:Blue (you);36:expect:Towns;39:click:@Blue (you);42:expect:Blue (you) ↑;44:click:@Blue (you) ↑;47:expect:Blue (you) ↓;50:key:Escape;52:key:Escape' },
    # The town screen's shell (ADR-294, ADR-296): T opens Castlebridge over Haven's key painting; B opens the Hall (building tiles
    # with their states), Escape closes it; R the recruitment window (creature cards), Recruit Footman opens the recruit dialog, Max, Recruit;
    # G the mage guild's window, a click on the dimmed painting closes it; Escape leaves the town.
    @{ Name = 'game-town-shell'; App = 'EternalWars.Game'; Frames = 90; Map = $townsMap
       Input = '3:key:Enter;12:key:T;20:key:B;32:key:Escape;38:key:R;48:press:Recruit Footman;56:press:Max;60:press:Recruit;68:key:G;74:click:200,300;80:key:Escape' },
    # Inverse finish on adventure actions, bulk controls and Hall symbols. The cursor setting stays independent.
    @{ Name = 'game-beige-icons'; App = 'EternalWars.Game'; Frames = 35; Map = $townsMap; Settings = '{ "interface": { "icons": "Beige", "cursors": "Coloured" } }'
       Input = '3:key:Enter;12:key:T;20:key:B;22:move:680,98;25:expect:Town Hall;30:key:Escape' },
    # The second font pairing (Marcellus SC and Fira Sans, ADR-294) on the same screens, for the owner's pick beside game-town-shell.
    @{ Name = 'game-fonts-b'; App = 'EternalWars.Game'; Frames = 60; Map = $townsMap; Args = @('--fonts=b')
       Input = '3:key:Enter;12:key:T;20:key:B;32:key:Escape;38:key:R;48:key:Escape;52:key:Escape;54:key:H' },
    # The army bars (ADR-294) on the new screen's bottom bar: Orrin walks into Castlebridge; his pikemen dragged into the garrison; Shift + drag
    # of the archers asks how many (the split dialog), Split takes half; Alt + click spreads the pikemen over the empty garrison slots; Orrin's
    # portrait dragged onto the garrison's empty frame moves him in; Swap is greyed with one hero; his frame dragged back leads him out. Then
    # the strip under the rows (ADR-407) on the picked stack: Send ↑ puts his archers into the garrison, Gather joins his pikemen, Singles
    # puts one into every free slot, Send all ↑ moves every pikeman but one to the garrison; Delete on the garrison's archers asks, Dismiss.
    @{ Name = 'game-town-armies'; App = 'EternalWars.Game'; Frames = 160; Map = $townsMap
       Input = '3:key:Enter;12:key:Up;26:drag:@20 | Pikeman>@—#1;34:hold:Shift,8;35:drag:@10 | Archer>@—#2;46:press:Split;54:hold:Alt,4;55:click:@20 | Pikeman;66:drag:@Hero Orrin>@No hero;78:drag:@Hero Orrin>@No hero;88:click:@10 | Archer;92:press:Send ↑;100:click:@5 | Pikeman;104:press:Gather;112:click:@20 | Pikeman;116:press:Singles;124:click:@14 | Pikeman;128:press:Send all ↑;136:click:@10 | Archer;140:key:Delete;146:press:Dismiss' },
    # Arrival (TOWN-23, ADR-306): Haven's layout loads in the background at the turn's start (Castlebridge is the town T opens); Orrin walks
    # into Castlebridge and the map's last frame fades through black into the hero shot; Escape leaves; T opens it again, faded the same way.
    @{ Name = 'game-town-arrival'; App = 'EternalWars.Game'; Frames = 64; Map = $townsMap
       Input = '3:key:Enter;12:key:Up;34:key:Escape;44:key:T;58:key:Escape' },
    # A route to a town loads its layout ahead (ADR-306): on the layouts map a click on Mosswatch's gate shows Orrin's route there (Sylvan's layout
    # loads in place of Haven's, loaded at the turn's start); a second click walks him in. What the visit brings waits for him (ADR-754): the status
    # bar says what the Elder Grove gave (ADR-762) as the question of the level's skill opens; then the screen fades into Mosswatch's scene; Escape leaves.
    @{ Name = 'game-town-route'; App = 'EternalWars.Game'; Frames = 90; Map = $townLayoutsMap
       Input = '3:key:Enter;12:click:1122,384;20:click:1122,384;30:expect-no:Confirm;30:expect-no:Orrin visits;42:expect:Orrin visits the Elder Grove: +1000 experience.;42:press:→ Basic;45:press:Confirm;50:expect-no:Continue;80:key:Escape' },
    # The same with instant heroes: no walk to wait for, the line, the question and the town still come in that order.
    @{ Name = 'game-town-route-instant'; App = 'EternalWars.Game'; Frames = 70; Map = $townLayoutsMap; Settings = '{ "speed": { "ownHeroes": "instant" } }'
       Input = '3:key:Enter;12:click:1122,384;20:click:1122,384;25:expect:Confirm;25:expect:Orrin visits the Elder Grove: +1000 experience.;27:press:→ Basic;30:press:Confirm;35:expect-no:Continue;60:key:Escape' },
    # The town screen opened (ADR-296): T opens Castlebridge (Haven's 3D scene behind the bottom bar, its icon grid of windows and buildings,
    # ADR-308); the governor list from its button; Escape twice leaves.
    @{ Name = 'game-town-open'; App = 'EternalWars.Game'; Frames = 70; Map = $townsMap
       Input = '3:key:Enter;12:key:T;48:press:No governor;58:key:Escape;62:key:Escape' },
    # Right clicks on controls without a sheet prime local hover without warping the shared desktop cursor.
    @{ Name = 'game-town-tooltips'; App = 'EternalWars.Game'; Frames = 60; Map = $townsMap
       Input = '3:key:Enter;12:key:T;20:rclick:1572,788;29:expect:No eligible upgrades fit your budget;32:rclick:1370,748;41:expect:Footman +18 · Pikeman +16;44:rclick:841,727;56:key:Escape' },
    # The town scene's budget (ADR-308): the overlay shown from the start and the 3D rendered 2560 wide, as at 1440p (--budget=2560x1440: its
    # numbers in the log every ten frames, each line naming the town type); T opens the first of the layouts map's towns, all fully built, ]
    # goes through the other seven, a while at each, then round them all again; Escape leaves. With the memory setting's Keep less (ADR-558) one
    # layout is kept and the video memory stays level, each town of another type loading behind the loading panel; with Auto (the default) the
    # layouts are kept while the game's video memory leaves room for one more under the preset budget, the ones used longest ago going past it.
    @{ Name = 'game-town-budget'; App = 'EternalWars.Game'; Frames = 300; Map = $upgradedTownMap; Args = @('--budget=2560x1440')
       Settings = '{ "interface": { "memory": "KeepLess" } }'
       Input = '3:key:Enter;12:key:T;34:key:Bracketright;56:key:Bracketright;78:key:Bracketright;100:key:Bracketright;122:key:Bracketright;144:key:Bracketright;166:key:Bracketright;188:key:Bracketright;200:key:Bracketright;212:key:Bracketright;224:key:Bracketright;236:key:Bracketright;248:key:Bracketright;260:key:Bracketright;272:key:Bracketright;290:key:Escape' },
    @{ Name = 'game-town-budget-kept'; App = 'EternalWars.Game'; Frames = 300; Map = $upgradedTownMap; Args = @('--budget=2560x1440')
       Input = '3:key:Enter;12:key:T;34:key:Bracketright;56:key:Bracketright;78:key:Bracketright;100:key:Bracketright;122:key:Bracketright;144:key:Bracketright;166:key:Bracketright;188:key:Bracketright;200:key:Bracketright;212:key:Bracketright;224:key:Bracketright;236:key:Bracketright;248:key:Bracketright;260:key:Bracketright;272:key:Bracketright;290:key:Escape' },
    # The loading panel (ADR-558): with Keep less, T opens the first town (its layout loaded at the turn's start), ] the next, of another type,
    # whose layout is neither kept nor loaded: "Loading the town…" over the screen's backdrop for a frame, then its scene; Escape.
    @{ Name = 'game-town-loading'; App = 'EternalWars.Game'; Frames = 60; Map = $townLayoutsMap; Settings = '{ "interface": { "memory": "KeepLess" } }'
       Input = '3:key:Enter;12:key:T;30:key:Bracketright;54:key:Escape' },
    # Roads as smooth curves (ADR-482): dirt bending at right angles, a fork, a diagonal staircase, a cobblestone loop and a long gravel run
    # with a diagonal turn; looked at from the start, then zoomed in on the bends (the hero's sight shows part of them).
    @{ Name = 'game-roads'; App = 'EternalWars.Game'; Frames = 30; Map = $roadsMap
       Input = '3:key:Enter;16:wheel:up,4,800,450' },
    # The same roads in the map editor, which shows the whole map without fog.
    @{ Name = 'editor-roads'; App = 'EternalWars.MapEditor'; Frames = 16; Map = $roadsMap; Input = '6:wheel:up,2,700,450' },
    # Beaches and cliff coasts (ADR-483) in the map editor, which shows the whole map without fog: a lake with beaches on the left, one ringed by
    # cliffs on the right, both with diagonal shores; then zoomed in on the cliffs.
    @{ Name = 'editor-coasts'; App = 'EternalWars.MapEditor'; Frames = 20; Map = $coastsMap; Input = '10:wheel:up,3,900,400' },
    # Pickups (ADR-484): every resource pile turned 30–45° off the grid, a chest, the three artifacts, a Pandora's Box and a campfire, each with
    # its warm rim and the round light under it; in the editor (no fog), then zoomed in, and in the game from Orrin's start.
    @{ Name = 'editor-pickups'; App = 'EternalWars.MapEditor'; Frames = 20; Map = $pickupsMap; Input = '10:wheel:up,4,700,420' },
    @{ Name = 'game-pickups'; App = 'EternalWars.Game'; Frames = 24; Map = $pickupsMap; Input = '3:key:Enter;12:wheel:up,3,800,420' },
    # Orrin previews gold without a floating action icon (20), rides towards the still visible pile (24), then collects it (30): no window
    # opens (ADR-754), the status bar says what was collected, and the next step is free at once.
    @{ Name = 'game-pickup-arrival'; App = 'EternalWars.Game'; Frames = 46; Map = $pickupsMap; Args = @('--show-cursor')
       Input = '3:key:Enter;8:key:Tab;17:move:680,463;18:click:680,463;23:click:680,463;24:expect-no:500 gold;32:expect:Orrin collects 500 gold;32:expect-no:Continue;34:key:Right;38:expect-no:Continue' },
    # An artifact opens a window, and only as Orrin reaches it (ADR-754): none on the click (23) nor during the ride (24).
    # While it is open the map waits: a step (31), a click on the next artifact (33) and End turn (36) do nothing, the wheel still zooms (39).
    # Continue has the focus, so Enter closes it (44), and the next step works again (47).
    @{ Name = 'game-artifact-arrival'; App = 'EternalWars.Game'; Frames = 56; Map = $pickupsMap; Args = @('--show-cursor')
       Input = '3:key:Enter;8:key:Tab;17:click:880,357;22:click:880,357;23:expect-no:Continue;24:expect-no:Continue;30:expect:Continue;31:key:Left;33:click:720,357;36:key:Z;39:wheel:up,2,800,300;42:expect:Continue;42:expect-focus:Continue;44:key:Enter;46:expect-no:Continue;47:key:Left' },
    # A walk is interrupted (ADR-761, ADR-770): Orrin rides slowly towards the mercury and a click on the gold only stops him on the way (28). The
    # next click there shows the route from where he stands (36) and one more sends him (41), so only the gold is collected. End turn pressed
    # during the ride waits for him, then asks (69).
    @{ Name = 'game-walk-interrupted'; App = 'EternalWars.Game'; Frames = 77; Map = $pickupsMap; Args = @('--show-cursor')
       Settings = '{ "speed": { "ownHeroes": "slow" } }'
       Input = '3:key:Enter;8:key:Tab;14:click:870,280;19:click:870,280;28:click:680,463;34:expect-no:collects;36:click:680,463;41:click:680,463;45:press:End turn;49:expect:The turn ends once the hero has arrived;49:expect-no:End the turn?;69:expect:End the turn?;73:key:Escape' },
    # The models' texture sets (ADR-552): the green family's crag and boulders with a deep forest and pines, the fire family's rocks on lava and
    # dead trees on swamp (the trees the nature models, ADR-554), the whole map in the editor, then at the closest zoom. Both budget tiers
    # use full textures. Legacy 256 px preferences select Medium.
    @{ Name = 'editor-shared-scenery'; App = 'EternalWars.MapEditor'; Frames = 20; Map = (Join-Path $PSScriptRoot 'smoke/shared-scenery.ewmap.json')
       Input = '10:wheel:down,3,720,430' },
    # Fixed deadwood comparison. Inspect frame 10 before zoom and 21 after zoom.
    @{ Name = 'editor-materials'; App = 'EternalWars.MapEditor'; Seed = 1; Frames = 23; Map = $materialsMap; Preferences = 'model_textures=1024'; Input = '12:wheel:up,3,680,370;14:move:500,200' },
    @{ Name = 'editor-materials-light'; App = 'EternalWars.MapEditor'; Seed = 1; Frames = 23; Map = $materialsMap; Preferences = 'model_textures=256'; Input = '12:wheel:up,3,680,370;14:move:500,200' },
    @{ Name = 'game-materials'; App = 'EternalWars.Game'; Seed = 1; Frames = 23; Map = $materialsMap; Settings = '{"interface":{"graphics":"High"}}'; Input = '3:key:Enter;12:wheel:up,3,800,380;14:move:1100,650' },
    @{ Name = 'game-materials-light'; App = 'EternalWars.Game'; Seed = 1; Frames = 23; Map = $materialsMap; Settings = '{"interface":{"graphics":"Medium"}}'; Input = '3:key:Enter;12:wheel:up,3,800,380;14:move:1100,650' },
    # Production deadwood pairs and controls. Keep the fixture on the real terrain and stand selection path.
    @{ Name = 'game-material-deadwood'; App = 'EternalWars.Game'; Seed = 1; Frames = 30; Map = (Join-Path $PSScriptRoot 'smoke/material-deadwood.ewmap.json')
       Settings = '{"interface":{"graphics":"High"}}'; Input = '3:key:Enter;12:wheel:up,4,800,380;14:move:1100,650;22:hold:Q,6,camera' },
    @{ Name = 'game-material-deadwood-light'; App = 'EternalWars.Game'; Seed = 1; Frames = 30; Map = (Join-Path $PSScriptRoot 'smoke/material-deadwood.ewmap.json')
       Settings = '{"interface":{"graphics":"Low"}}'; Input = '3:key:Enter;12:wheel:up,4,800,380;14:move:1100,650;22:hold:Q,6,camera' },
    @{ Name = 'editor-material-deadwood'; App = 'EternalWars.MapEditor'; Seed = 1; Frames = 23; Map = (Join-Path $PSScriptRoot 'smoke/material-deadwood.ewmap.json')
       Preferences = 'model_textures=1024'; Input = '12:wheel:up,3,680,370;14:move:500,200' },
    @{ Name = 'editor-material-deadwood-light'; App = 'EternalWars.MapEditor'; Seed = 1; Frames = 23; Map = (Join-Path $PSScriptRoot 'smoke/material-deadwood.ewmap.json')
       Preferences = 'model_textures=256'; Input = '12:wheel:up,3,680,370;14:move:500,200' },
    # With wind and mist disabled, walk through every zoom step from the nearest stop to the farthest, then pan.
    @{ Name = 'game-material-range'; App = 'EternalWars.Game'; Seed = 1; Frames = 68; Map = (Join-Path $PSScriptRoot 'smoke/material-grove.ewmap.json')
       Settings = '{"interface":{"graphics":"High","atmosphere":false}}'
       Input = '3:key:Enter;10:wheel:up,7,800,380;12:move:1100,650;' +
         ((0..22 | ForEach-Object { "$((14 + $_ * 2)):wheel:down,1,800,380" }) -join ';') + ';60:hold:D,4' },
    @{ Name = 'game-material-grove'; App = 'EternalWars.Game'; Seed = 1; Frames = 55; Map = (Join-Path $PSScriptRoot 'smoke/material-grove.ewmap.json')
       Settings = '{"interface":{"graphics":"High"}}'; Input = '3:key:Enter;12:wheel:up,4,800,380;14:move:1100,650;22:hold:Q,6,camera;29:hold:E,12;42:hold:Q,5,camera;48:wheel:down,8,800,380;49:hold:D,4' },
    @{ Name = 'game-material-grove-light'; App = 'EternalWars.Game'; Seed = 1; Frames = 55; Map = (Join-Path $PSScriptRoot 'smoke/material-grove.ewmap.json')
       Settings = '{"interface":{"graphics":"Low"}}'; Input = '3:key:Enter;12:wheel:up,4,800,380;14:move:1100,650;22:hold:Q,6,camera;29:hold:E,12;42:hold:Q,5,camera;48:wheel:down,8,800,380;49:hold:D,4' },
    @{ Name = 'editor-material-grove'; App = 'EternalWars.MapEditor'; Seed = 1; Frames = 23; Map = (Join-Path $PSScriptRoot 'smoke/material-grove.ewmap.json')
       Preferences = 'model_textures=1024'; Input = '12:wheel:up,4,680,370;14:move:500,200' },
    @{ Name = 'editor-material-grove-light'; App = 'EternalWars.MapEditor'; Seed = 1; Frames = 23; Map = (Join-Path $PSScriptRoot 'smoke/material-grove.ewmap.json')
       Preferences = 'model_textures=256'; Input = '12:wheel:up,4,680,370;14:move:500,200' },
    @{ Name = 'game-material-quarry'; App = 'EternalWars.Game'; Seed = 1; Frames = 55; Map = (Join-Path $PSScriptRoot 'smoke/material-quarry.ewmap.json')
       Settings = '{"interface":{"graphics":"High"}}'; Input = '3:key:Enter;12:wheel:up,4,800,380;14:move:1100,650;22:hold:Q,6,camera;29:hold:E,12;42:hold:Q,5,camera;48:wheel:down,8,800,380;49:hold:D,4' },
    @{ Name = 'game-material-quarry-light'; App = 'EternalWars.Game'; Seed = 1; Frames = 55; Map = (Join-Path $PSScriptRoot 'smoke/material-quarry.ewmap.json')
       Settings = '{"interface":{"graphics":"Low"}}'; Input = '3:key:Enter;12:wheel:up,4,800,380;14:move:1100,650;22:hold:Q,6,camera;29:hold:E,12;42:hold:Q,5,camera;48:wheel:down,8,800,380;49:hold:D,4' },
    @{ Name = 'editor-material-quarry'; App = 'EternalWars.MapEditor'; Seed = 1; Frames = 23; Map = (Join-Path $PSScriptRoot 'smoke/material-quarry.ewmap.json')
       Preferences = 'model_textures=1024'; Input = '12:wheel:up,4,680,370;14:move:500,200' },
    @{ Name = 'editor-material-quarry-light'; App = 'EternalWars.MapEditor'; Seed = 1; Frames = 23; Map = (Join-Path $PSScriptRoot 'smoke/material-quarry.ewmap.json')
       Preferences = 'model_textures=256'; Input = '12:wheel:up,4,680,370;14:move:500,200' },
    @{ Name = 'editor-scenery-models'; App = 'EternalWars.MapEditor'; Frames = 22; Map = $sceneryMap; Input = '6:wheel:up,3,680,370;12:wheel:up,10,680,370' },
    @{ Name = 'editor-scenery-models-light'; App = 'EternalWars.MapEditor'; Frames = 22; Map = $sceneryMap; Preferences = 'model_textures=256'; Input = '6:wheel:up,3,680,370;12:wheel:up,10,680,370' },
    # The same in the game from Blue's hero, at the closest zoom: High and Medium use the same full textures.
    @{ Name = 'game-scenery-models'; App = 'EternalWars.Game'; Frames = 24; Map = $sceneryMap; Input = '3:key:Enter;12:wheel:up,10,800,380' },
    @{ Name = 'game-scenery-models-medium'; App = 'EternalWars.Game'; Frames = 24; Map = $sceneryMap; Settings = '{ "interface": { "graphics": "Medium" } }'
       Input = '3:key:Enter;12:wheel:up,10,800,380' },
    # The nature catalog (ADR-554): woods, groves, dead stands, bushes, flower beds and obstacles on grass, forest floor, swamp, snow, sand,
    # highlands, wasteland and dirt, each piece's trees of its ground and stand, turned and sized at random, and the ground clutter's plants; the
    # whole map in the editor, then closer over the forest floor and the swamp; in the game from Blue's hero at a middle zoom.
    @{ Name = 'editor-atmosphere'; App = 'EternalWars.MapEditor'; Frames = 48; Map = (Join-Path $PSScriptRoot 'smoke/atmosphere.ewmap.json')
       Input = '8:press:Atmosphere;20:wheel:up,2,810,450;28:click:710,400;39:key:Ctrl+Z' },
    @{ Name = 'editor-atmosphere-small'; App = 'EternalWars.MapEditor'; Frames = 30; Resolution = '1280x720'; Map = (Join-Path $PSScriptRoot 'smoke/atmosphere.ewmap.json')
       Input = '8:press:Atmosphere;17:press:Fill;22:click:550,320;27:key:Ctrl+Z' },
    @{ Name = 'game-atmosphere'; App = 'EternalWars.Game'; Frames = 78; Map = (Join-Path $PSScriptRoot 'smoke/atmosphere.ewmap.json')
       Input = '3:key:Enter;10:wheel:up,5,800,400;12:move:40,60;16:hold:D,9;46:hold:A,12' },
    # Compare the sawmill's Inferno charge with the windmill, then its new Haven charge with the dwelling.
    @{ Name = 'game-flags'; App = 'EternalWars.Game'; Frames = 64; Map = (Join-Path $PSScriptRoot 'smoke/flags.ewmap.json')
       Input = '3:key:Enter;12:expect:End turn;15:wheel:up,7,800,400;29:key:Up;42:hold:E,7;52:wheel:down,24,800,400' },
    # Preview the route into the sawmill with coloured icons, then check the dark charge on the yellow garden.
    @{ Name = 'game-flags-low'; App = 'EternalWars.Game'; Frames = 35; Map = (Join-Path $PSScriptRoot 'smoke/flags.ewmap.json'); Resolution = '1920x1080'
       Settings = '{"interface":{"graphics":"Low","icons":"Coloured","atmosphere":false}}'
       Args = @('--light-day=4'); Input = '3:key:Enter;12:expect:End turn;14:click:960,500;21:wheel:up,5,960,550' },
    # The map's hover card (ADR-755) over what another player holds: Red's windmill and Yellow's garden name their owners. Blue's own dwelling
    # and the free ore pit, hovered between and after them, have no card, only the status bar's words. Red's town has none either: its owner is
    # on the status bar.
    @{ Name = 'game-map-card'; App = 'EternalWars.Game'; Frames = 56; Map = (Join-Path $PSScriptRoot 'smoke/flags.ewmap.json')
       Input = '3:key:Enter;12:expect:End turn;14:move:900,408;20:expect:Owner: Red;22:move:675,417;28:expect:Footman waiting;30:move:679,542;36:expect:Owner: Yellow;38:move:833,242;44:expect:+2 ore a day;46:move:975,283;52:expect:Ashfall;52:expect:Owner: Red' },
    @{ Name = 'editor-flags'; App = 'EternalWars.MapEditor'; Frames = 26; Map = (Join-Path $PSScriptRoot 'smoke/flags.ewmap.json')
       Input = '6:wheel:up,4,700,400;15:hold:Q,7' },
    @{ Name = 'editor-landmarks'; App = 'EternalWars.MapEditor'; Frames = 30; Map = (Join-Path $PSScriptRoot 'smoke/landmarks.ewmap.json')
       Input = '5:wheel:down,5,700,400;18:wheel:up,7,700,400' },
    @{ Name = 'game-landmarks'; App = 'EternalWars.Game'; Frames = 30; Map = (Join-Path $PSScriptRoot 'smoke/landmarks.ewmap.json')
       Input = '3:key:Enter;16:wheel:up,4,800,400' },
    @{ Name = 'editor-regional-landmarks'; App = 'EternalWars.MapEditor'; Frames = 30; Map = (Join-Path $PSScriptRoot 'smoke/regional-landmarks.ewmap.json')
       Input = '6:wheel:down,5,700,400;18:wheel:up,7,700,400' },
    @{ Name = 'game-regional-landmarks'; App = 'EternalWars.Game'; Frames = 30; Map = (Join-Path $PSScriptRoot 'smoke/regional-landmarks.ewmap.json')
       Input = '3:key:Enter;16:wheel:up,4,800,400' },
    @{ Name = 'editor-nature'; App = 'EternalWars.MapEditor'; Frames = 24; Map = $natureMap; Input = '4:wheel:down,4,680,370;14:wheel:up,7,600,330' },
    @{ Name = 'game-nature'; App = 'EternalWars.Game'; Frames = 24; Map = $natureMap; Input = '3:key:Enter;12:wheel:up,4,800,380' },
    # The same map's last band: giant skeletons on beach, tundra and cursed lands, a creature's bones, and the hamlet's buildings on grass.
    @{ Name = 'editor-nature-remains'; App = 'EternalWars.MapEditor'; Frames = 30; Map = $natureMap; Input = '4:hold:S,9;16:hold:D,5' },
    # The village models (ADR-560): Medieval Hamlet II to IV's eighteen buildings and Rural Equipment I and II's twelve farmyard props on dirt,
    # highlands and swamp; the whole map in the editor, then closer; in the game from Blue's hero at a middle zoom.
    @{ Name = 'editor-village'; App = 'EternalWars.MapEditor'; Frames = 24; Map = $villageMap; Input = '4:wheel:down,4,680,370;14:wheel:up,6,560,300' },
    @{ Name = 'game-village'; App = 'EternalWars.Game'; Frames = 24; Map = $villageMap; Input = '3:key:Enter;12:wheel:up,3,800,300' },
    @{ Name = 'game-mills'; App = 'EternalWars.Game'; Frames = 48; Map = (Join-Path $PSScriptRoot 'smoke/mills.ewmap.json'); Input = '3:key:Enter;12:wheel:up,4,800,400' },
    # The fells and backwater (ADR-561): Drowned Reaches and Shallow Backwater I and II's pieces standing by their waterline in a shallow lake
    # ringed by swamp, Tundra Fells, Outcrops and Treeline's on tundra with the heath's plants and the stones among its clutter; the whole map in
    # the editor, then closer over the water and over the tundra; in the game from Blue's hero on the tundra at a middle zoom.
    @{ Name = 'editor-fells'; App = 'EternalWars.MapEditor'; Frames = 30; Map = $fellsMap; Input = '4:wheel:down,4,680,370;12:wheel:up,6,520,330;22:hold:D,6' },
    @{ Name = 'game-fells'; App = 'EternalWars.Game'; Frames = 24; Map = $fellsMap; Input = '3:key:Enter;12:wheel:up,3,800,300' },
    # The thin grounds (ADR-562): the cursed lands' thorns, blighted trees and graves, the desert scrub and the shore's wrecks and driftwood
    # with their clutter; the editor shows the whole map, the game the beach and its shallows by the blue hero.
    @{ Name = 'editor-shores'; App = 'EternalWars.MapEditor'; Frames = 30; Map = $shoresMap; Input = '4:wheel:down,4,680,370;12:wheel:up,6,520,330;22:hold:A,6' },
    @{ Name = 'game-shores'; App = 'EternalWars.Game'; Frames = 24; Map = $shoresMap; Input = '3:key:Enter;12:wheel:up,3,800,300' },
    # The ridges and red rock (ADR-564): the wasteland's scrub and buttes, rocky ground's outcrops and treeline stands, the sand's scrub
    # and the cursed lands' webs and graves with their clutter; the editor shows the whole map, the game the wasteland and sand by the blue hero.
    @{ Name = 'editor-ridges'; App = 'EternalWars.MapEditor'; Frames = 30; Map = $ridgesMap; Input = '4:wheel:down,4,680,370;12:wheel:up,6,520,330;22:hold:A,6' },
    @{ Name = 'game-ridges'; App = 'EternalWars.Game'; Frames = 24; Map = $ridgesMap; Input = '3:key:Enter;12:wheel:up,3,800,300' },
    # The towns' stand-in looks (ADR-497): the eight factions' towns, each filling its 7 × 7 footprint with the corners cut (walls on the outline,
    # eight towers, the gatehouse, the citadel, the landmark, the streets); the whole map in the editor, then zoomed in.
    @{ Name = 'editor-towns'; App = 'EternalWars.MapEditor'; Frames = 22; Map = $townLayoutsMap; Input = '10:wheel:up,3,500,330' },
    @{ Name = 'game-towns'; App = 'EternalWars.Game'; Frames = 22; Map = $townLayoutsMap; Input = '3:key:Enter;12:wheel:down,3,800,450' },
    # The atmosphere (ADR-488, ADR-489): Castlebridge's map lit as on day 4 (full day) and day 7 (dusk: the low orange sun, the mist, fireflies);
    # the map's environment with ambient occlusion, the valley mist, cloud shadows, the colour grade, the wind and the birds; banners flap,
    # chimneys smoke. The hero walks two tiles east (eased, dust under it) and the camera glides back to it with Tab (ADR-485).
    @{ Name = 'game-day'; App = 'EternalWars.Game'; Frames = 60; Map = $townsMap; Args = @('--light-day=4'); Input = '3:key:Enter;14:key:Right;16:key:Right;30:hold:D,10;44:key:Tab' },
    @{ Name = 'game-dusk'; App = 'EternalWars.Game'; Frames = 40; Map = $townsMap; Args = @('--light-day=7'); Input = '3:key:Enter;20:wheel:up,2,800,420' },
    # The graphics level (ADR-530) on the same map at dusk: the whole look (High) first; the Settings tab sets Medium (no ambient occlusion, the
    # mist as height fog, half the fireflies), then Low (no bloom, fireflies or nebula, hard shadows, the 3D at three quarters of the window),
    # Scroll past the preview. The graphics row precedes the independent scenery distance, also Medium.
    @{ Name = 'game-graphics'; App = 'EternalWars.Game'; Frames = 84; Map = $townsMap; Args = @('--light-day=7')
       Input = '3:key:Enter;8:wheel:up,2,800,420;22:key:F10;24:click:@Graphics;27:wheel:down,5,850,520;30:click:@High;33:choose:Medium;36:press:Apply;40:key:Escape;53:key:F10;55:click:@Graphics;58:wheel:up,18,850,520;61:wheel:down,5,850,520;64:click:@Medium#1;67:choose:Low;70:expect:Low;71:press:Apply;75:key:Escape' },
    # The town's 3D scene (ADR-297): T opens Castlebridge (Haven's layout behind the bars, the map put away); a click on the tavern opens the
    # Tavern window, one on the keep the Hall; a right click on the Footman's dwelling its information; Escape leaves, and
    # the map is back.
    @{ Name = 'game-town-scene'; App = 'EternalWars.Game'; Frames = 76; Map = $townsMap
       Input = '3:key:Enter;12:key:T;20:click:656,584;30:key:Escape;36:click:468,248;46:key:Escape;50:move:536,464;54:rclick:536,464;62:key:Escape;66:key:Escape;70:key:Escape' },
    # The town camera (TOWN-14, ADR-302): T opens Castlebridge at the hero shot; a click on the tavern opens its window at once while the camera
    # eases toward it, Escape eases back; E held turns the view to its 25° stop, two wheel turns zoom in two steps; B opens the Hall and the
    # camera eases to the keep from there, Escape back; Q held turns it the other way, the wheel and − zoom out; Escape leaves.
    @{ Name = 'game-town-camera'; App = 'EternalWars.Game'; Frames = 110; Map = $townsMap
       Input = '3:key:Enter;12:key:T;20:click:656,584;34:key:Escape;44:hold:E,24;56:wheel:up,2,800,300;70:key:B;82:key:Escape;88:hold:Q,14;96:wheel:down,1,800,300;98:key:Minus;106:key:Escape' },
    # Hover and pick (ADR-304): T opens Castlebridge; the pointer over the tavern outlines it in bronze (its name and state on the status bar),
    # over the caravan's empty plot a ghost of it shows; → walks the ring of plots and ← back, Enter opens the one reached (the Stables' land: the
    # Hall with the Stables selected); "Show in town" closes the Hall and shows the Stables' ghost, the camera eased toward it; Escape puts it away;
    # a click on the caravan's land opens the Hall with the Caravan selected; Escape twice leaves.
    @{ Name = 'game-town-pick'; App = 'EternalWars.Game'; Frames = 124; Map = $townsMap
       Input = '3:key:Enter;12:key:T;20:move:656,584;28:move:792,644;34:key:Right;40:key:Right;46:key:Right;52:key:Right;58:key:Right;63:key:Right;67:key:Right;71:key:Left;76:key:Enter;84:press:Show in town;98:key:Escape;106:click:792,644;114:key:Escape;118:key:Escape' },
    # The eight town layouts (ADR-300): Blue holds a town of each type with everything built; T opens the first, ] goes through the other seven
    # (each layout loaded, every plot shown; a layout without a plot for one of its town's buildings or lines reports an error); Escape leaves.
    @{ Name = 'game-town-layouts'; App = 'EternalWars.Game'; Frames = 104; Map = $townLayoutsMap
       Input = '3:key:Enter;12:key:T;24:key:Bracketright;34:key:Bracketright;44:key:Bracketright;54:key:Bracketright;64:key:Bracketright;74:key:Bracketright;84:key:Bracketright;96:key:Escape' },
    @{ Name = 'game-town-upgrades'; App = 'EternalWars.Game'; Frames = 104; Map = $upgradedTownMap
       Input = '3:key:Enter;12:key:T;24:key:Bracketright;34:key:Bracketright;44:key:Bracketright;54:key:Bracketright;64:key:Bracketright;74:key:Bracketright;84:key:Bracketright;96:key:Escape' },
    @{ Name = 'game-town-alternates'; App = 'EternalWars.Game'; Frames = 104; Map = $alternateTownMap
       Input = '3:key:Enter;12:key:T;24:key:Bracketright;34:key:Bracketright;44:key:Bracketright;54:key:Bracketright;64:key:Bracketright;74:key:Bracketright;84:key:Bracketright;96:key:Escape' },
    # Four stages of Haven (ADR-301, ADR-809). T opens the village. Step through Fort, Citadel and Castle with ].
    # Houses fill the streets and the two closed plots at Capitol level. The lakeside stays open at every step.
    @{ Name = 'game-town-states'; App = 'EternalWars.Game'; Frames = 60; Map = $townStatesMap
       Input = '3:key:Enter;12:key:T;24:key:Bracketright;34:key:Bracketright;44:key:Bracketright;54:key:Escape' },
    # Switching towns (ADR-296): T opens Castlebridge, ] opens Dawnford, [ comes back, ] goes on again; Escape leaves.
    @{ Name = 'game-town-switch'; App = 'EternalWars.Game'; Frames = 64; Map = $magicMap
       Input = '3:key:Enter;12:key:T;22:key:Bracketright;34:key:Bracketleft;46:key:Bracketright;58:key:Escape' },
    # The Hall (ADR-296) over Haven's 3D scene (ADR-308): B opens it; the Brotherhood tile (the tavern's second level) selected shows its card, Build builds it: the Hall
    # closes and the construction scene plays (ADR-304: the tavern rising through its scaffolding); B opens the Hall again, the Archer's
    # dwelling selected shows what it needs; Escape three times leaves: the town list's entry has the green check mark for a town that built today (ADR-553).
    @{ Name = 'game-town-build'; App = 'EternalWars.Game'; Frames = 90; Map = $townsMap
       Input = '3:key:Enter;12:key:T;20:key:B;26:wheel:down,3,120,360;30:click:@Brotherhood;40:press:Build;60:key:B;68:click:@Archer;76:key:Escape;80:key:Escape;84:key:Escape' },
    # The Hall kept open (ADR-545), at instant speed, where no construction scene closes it: B, inspect the Archer's dwelling and close its modal; Recruit all from
    # the bottom bar spends gold while the Hall is open (the footmen and pikemen join the garrison, the quick recruitment row shows none
    # waiting, the Hall's prices follow the purse); Build then puts up the Archer's dwelling with the Hall still open: every tile
    # that said "can build" now says "tomorrow", the dwelling built, and on the bottom bar the growth 10 more, the archers' cell with
    # 10 waiting and Recruit all able again; Escape twice.
    @{ Name = 'game-town-hall-open'; App = 'EternalWars.Game'; Frames = 76; Map = $townsMap; Settings = '{ "speed": { "ownHeroes": "instant" } }'
       Input = '3:key:Enter;12:key:T;20:key:B;26:click:@Archer;32:key:Escape;36:press:Recruit all;42:press:Recruit;50:click:@Archer;58:click:@Build;66:key:Escape;70:key:Escape' },
    # Recruiting (ADR-296, ADR-516): R, pick the Pikeman in the creature column and show the upgraded one (its Recruit greyed, the dwelling not
    # upgraded), the Griffin (not built: faded, its card shown, Recruit greyed), back to the Footman, Recruit Footman with its destination, Max, Recruit; Recruit all shows its summary, Recruit; then the
    # Pikeman's dwelling window from the bottom bar's quick recruitment row (its slot shows how many wait); Escape twice leaves.
    @{ Name = 'game-town-recruit'; App = 'EternalWars.Game'; Frames = 104; Map = $townsMap
       Input = '3:key:Enter;12:key:T;20:key:R;26:press:Pikeman;30:press:Upgraded;34:press:Griffin;38:press:Footman;42:press:Recruit Footman;50:press:Max;56:press:Recruit;64:press:Recruit all;74:press:Recruit;82:key:Escape;86:press:Pikeman dwelling;96:key:Escape;100:key:Escape' },
    # The other windows (ADR-296) in a town with them all: G the mage guild's shelves, V the tavern, M the marketplace (gold for ore, Trade),
    # S the blacksmith's cards, F the defences, C the caravan; Escape twice leaves.
    @{ Name = 'game-market-small'; App = 'EternalWars.Game'; Frames = 46; Map = $caravanMap; Resolution = '1280x720'
       Input = '3:key:Enter;12:key:T;20:key:M;24:move:310,227;25:expect:Give · Lumber;27:press:Max;33:press:Trade;41:key:Escape' },
    @{ Name = 'game-town-windows'; App = 'EternalWars.Game'; Frames = 100; Map = $caravanMap
       Input = '3:key:Enter;12:key:T;20:key:G;30:key:V;40:key:M;50:press:Trade;58:key:S;68:key:F;78:key:C;88:key:Escape;94:key:Escape' },
    # The hero screen (ADR-407) on Elodie Marsh: pick the Cape of Conjuring (the cloak slot is ringed) and click the slot,
    # Join the Ring of the Magi, double click the Boots of Speed on (her Pilgrim's Boots come off), drag the plate onto the body, filter the
    # backpack by the empty shield slot and back, sort it by tier, pick the Iron Band and drop it with Escape, hover the first carried artifact
    # (its description on the status bar), the helm's information window, the Tight formation (ADR-462), the spell book's window and Escape out of it, Valeska from
    # the hero list (the second button so named: the map's hero list is under the screen), [ back to Elodie, Ctrl + Tab opens and closes the spell
    # book, H closes and H opens again, Tab brings the
    # focus in, the Hearth Charm clicked (focused), Escape drops it and Enter puts it on; her footmen picked and the action strip's One splits one off; Dismiss hero, its question (Cancel focused: → to
    # Dismiss, then Enter), then T opens Brightwall and V its tavern, which offers Elodie Marsh again (ADR-407). The seed is fixed: with it
    # Elodie is the first Haven hero of week 1's tavern pool, so the tavern's native slot is hers once she is off the map.
    @{ Name = 'game-hero-screen'; App = 'EternalWars.Game'; Frames = 180; Map = $heroScreenMap; Seed = 405099357
       Input = '3:key:Enter;10:key:H;16:click:@Cape of Conjuring;20:click:@Cloak: —;26:click:@Join;32:dclick:@Boots of Speed;40:drag:@Plate of the Faithful>@Body: —;48:click:@Shield: —;52:click:@Shield: —;56:click:@Sort: Slot;58:choose:Sort: Tier;64:click:@Iron Band;68:key:Escape;70:move:1016,756;82:rclick:@Helm of Chaos;86:key:Escape;88:click:@Tight;90:click:@Spell book;94:key:Escape;100:click:@Valeska#2;104:key:Bracketleft;108:key:Ctrl+Tab;110:key:Ctrl+Tab;112:key:H;116:key:H;120:key:Tab;124:click:@Hearth Charm;128:key:Escape;130:key:Enter;132:click:@10 | Footman;134:press:One;136:click:@Dismiss hero;142:key:Right;146:key:Enter;154:key:T;162:key:V' },
    # Check the spell book and stacked relic actions beside the boots at minimum width.
    @{ Name = 'game-hero-relic-720p'; App = 'EternalWars.Game'; Frames = 75; Map = $heroScreenMap; Resolution = '1280x720'; Seed = 405099357
       Input = '3:key:Enter;10:key:H;16:click:@Cape of Conjuring;20:click:@Cloak: —;25:expect:Join;27:click:@Join;33:expect:Take apart;36:click:@Take apart;41:expect:Join;44:click:@Spell book;50:key:Escape;54:key:Bracketright;62:key:Bracketleft;68:expect:Join;71:key:H' },
    # Compare the same slot layout on all four figures, then empty and refill Aldric's weapon and shield slots.
    # Check Aldric beside Elodie in exchange before and after picking a ring (ADR-701, ADR-704).
    @{ Name = 'game-hero-figures'; App = 'EternalWars.Game'; Frames = 120; Map = Join-Path $PSScriptRoot 'smoke/hero-figures.ewmap.json'
       Input = '3:key:Enter;10:key:H;15:expect:Aldric Vane;18:key:Bracketright;23:expect:Maren Holt;26:key:Bracketright;31:expect:Elodie Marsh;34:key:Bracketright;39:expect:Ansel Wren;42:key:Bracketright;47:expect:Aldric Vane;49:dclick:@Lion''s Shield of Courage;53:expect:Backpack 2/50;55:dclick:@Sword of Judgement;60:expect:Backpack 3/50;62:dclick:@Lion''s Shield of Courage;67:expect:Backpack 2/50;69:dclick:@Sword of Judgement;74:expect:Backpack 1/50;76:key:H;80:key:Right;86:expect:Transfer All;88:click:@Iron Band;94:key:Escape;97:click:@Spell book#2;104:key:Escape;110:expect:Transfer All;114:click:@Done' },
    # Artifact descriptions on the status bar (ADR-407, ADR-544, ADR-757): on Elodie's hero screen the pointer rests on her first carried
    # artifact (its slot, what it gives and how much of its set she wears), on the second, with which a relic could be assembled, then on her worn helm.
    @{ Name = 'game-artifact-tooltip'; App = 'EternalWars.Game'; Frames = 60; Map = $heroScreenMap; Seed = 405099357
       Input = '3:key:Enter;10:key:H;16:move:1100,150;17:move:1104,154;22:expect:Pilgrim''s Road: 1 of 3 worn;32:move:1176,150;33:move:1180,154;38:expect:Put on: Ring of the Magi can be assembled;46:move:787,84;47:move:791,88;52:expect:+3 Knowledge' },
    # The hero screen on the controller (ADR-407, ADR-460): her footmen clicked (focused), X lists the action strip's buttons, the d-pad goes
    # to One and A splits one off; the Cape of Conjuring clicked, X and A put it on; Y opens its information beside it and Y closes it; B
    # drops the pick and closes the screen.
    @{ Name = 'game-hero-screen-controller'; App = 'EternalWars.Game'; Frames = 64; Map = $heroScreenMap; Seed = 405099357
       Input = '3:key:Enter;10:key:H;16:click:@10 | Footman;20:joy:X;24:joy:DpadDown;26:joy:DpadDown;28:joy:A;32:click:@Cape of Conjuring;36:joy:X;40:joy:DpadDown;42:joy:A;46:click:@Cape of Conjuring;48:joy:Y;54:joy:Y;58:joy:B;60:joy:B' },
    # Preview the actual stack counts and destination of a worn blade. Split across, undo, reverse and finish.
    @{ Name = 'game-exchange-preview-720p'; App = 'EternalWars.Game'; Frames = 99; Map = $exchangeMap; Resolution = '1280x720'
       Input = '3:key:Enter;10:key:Right;16:click:@10 | Footman;20:expect:Footman   10 → 1;21:expect:Footman   0 → 9;23:click:@Split and send;27:press:Half;31:expect:Orrin 5   ·   Valeska 5;32:expect:Footman   10 → 5;33:press:Send;37:expect:Troops 5;38:click:@Undo;43:click:@Rusted Blade;47:expect:Worn 1 → 0;48:expect:Backpack 0 → 1;50:click:@Transfer selected;55:expect:Backpack 1/50;56:click:@Undo;61:click:@Reverse direction;65:expect:Transfer ←;67:click:@Transfer All;72:expect:Troops 1   ·;74:click:@Undo;78:expect:Both heroes are back;79:click:@Hero cards;83:expect:No secondary skills;86:click:@Hero cards;90:expect:Backpack 1/50;93:click:@Done' },
    # The hero card and the army panel remain reachable together at the smallest supported height.
    @{ Name = 'game-hero-formation-720p'; App = 'EternalWars.Game'; Frames = 68; Map = $heroScreenMap; Resolution = '1280x720'; Seed = 405099357
       Input = '3:key:Enter;10:key:H;16:expect:Siege only;17:expect:Missing;18:key:Tab;22:expect:Treasury · Basic;23:expect:Secondary skills;24:joy:DpadRight;28:expect:Prospecting · Not learned;29:expect:Secondary skills;30:click:@Tight;32:move:68,476;34:expect:Treasury · Basic;34:expect:Secondary skills;36:click:@10 | Footman;40:press:One;45:click:@Dismiss hero;50:expect:Dismiss Elodie Marsh?;51:expect:Healing Tent;52:expect:Backpack (6);53:expect:Spell book;55:key:Enter;60:expect:Secondary skills;62:key:H' },
    # An explicit target swaps different creatures or puts the displaced axe in the receiver's backpack.
    @{ Name = 'game-exchange-targets'; App = 'EternalWars.Game'; Frames = 84; Map = $exchangeMap
       Input = '3:key:Enter;10:key:Right;16:click:@10 | Footman;19:move:934,800;20:move:936,800;21:move:938,800;23:expect:10 Footman → 8 Archer;24:expect:8 Archer → 10 Footman;26:click:@8 | Archer;31:click:@Undo;36:click:@Rusted Blade;40:move:1022,256;41:move:1024,258;42:move:1028,260;44:expect:Equip Rusted Blade · Pack Centaur''s Axe;46:click:@Centaur''s Axe;51:key:Ctrl+Z;56:drag:@Iron Band>@Ring: —;61:hold:Shift,5;62:drag:@10 | Footman>1180,812;68:expect:Footman   10 → 5;69:expect:Footman   0 → 5;70:expect:Orrin 5   ·   Valeska 5;72:key:Escape;78:click:@Done' },
    # The exchange screen (ADR-407): Orrin steps onto Valeska. The footmen's hover badge; Alt + → gives his whole army
    # (one footman stays), Space swaps the armies, Alt + ← is refused (her one footman stays); give every artifact right, Ctrl +
    # Space swaps the worn sets, the hover badge on his axe; her Iron Band dragged onto his ring, Shift + ← gives hers back, Ctrl + → gives
    # everything right (the machines, which both have, stay out); Ctrl + Z reverts all of it (HXS-5), so Undo is greyed and its click does
    # nothing; Escape ends the exchange.
    @{ Name = 'game-exchange'; App = 'EternalWars.Game'; Frames = 70; Map = $exchangeMap
       Input = '3:key:Enter;10:key:Right;16:move:144,812;20:key:Alt+Right;24:key:Space;28:key:Alt+Left;32:click:@Transfer artifacts;36:key:Ctrl+Space;40:move:422,258;44:drag:@Iron Band>@Ring: —;48:key:Shift+Left;52:key:Ctrl+Right;56:key:Ctrl+Z;60:click:@Undo;64:key:Escape' },
    # A hero hired in Brightwall's tavern (T, then V) stands at the town's entrance with its model on the map once the town screen closes
    # (ADR-465).
    @{ Name = 'game-hire-hero'; App = 'EternalWars.Game'; Frames = 44; Map = $heroScreenMap; Seed = 405099357
       Input = '3:key:Enter;10:key:T;18:key:V;24:press:Hire;30:key:Escape;34:key:Escape' },
    # The tavern's sheet (ADR-508, ADR-512): Ivo Varro's card with Shield of Faith beside the specialty; a click on the spell book's tile opens
    # his book, Escape closes it; Neriah's sheet (two skill groups) keeps every box where Ivo's was; Escape closes the window, then the town.
    @{ Name = 'game-tavern-book'; App = 'EternalWars.Game'; Frames = 54; Map = $heroScreenMap; Seed = 3
       Input = '3:key:Enter;10:key:T;18:key:V;26:click:1170,285;36:key:Escape;40:click:@Neriah;48:key:Escape;52:key:Escape' },
    # Four offers at minimum size. Select the lower-right portrait and hire from the header.
    @{ Name = 'game-tavern-720p'; App = 'EternalWars.Game'; Frames = 52; Map = $fullTownMap; Resolution = '1280x720'; Seed = 3
       Input = '3:key:Enter;10:key:T;18:key:V;26:click:300,380;33:expect:Hire;36:click:1070,90;43:expect:Eredan joins you.;46:key:Escape;50:key:Escape' },
    @{ Name = 'game-town-gaps-720p'; App = 'EternalWars.Game'; Frames = 46; Map = $sparseTownMap; Resolution = '1280x720'; Seed = 3
       Input = '3:key:Enter;10:key:T;18:key:V;26:click:300,380;31:expect:Hire;34:key:Escape;38:press:Griffin dwelling;44:key:Escape' },
    # Two own heroes meet by mouse (ADR-465): the pointer rests on Valeska in the hero list, and her card shows beside it (the selected hero has
    # none, ADR-757); with Orrin selected a click on her shows the route, the second click walks there and the exchange screen opens; Escape ends it.
    @{ Name = 'game-meet-by-click'; App = 'EternalWars.Game'; Frames = 30; Map = $exchangeMap
       Input = '3:key:Enter;5:move:46,686;8:expect:Valeska, level 1;10:click:840,425;14:click:840,425;26:key:Escape' },
    # The exchange's mouse gestures (ADR-407 step 5), at points as the badges are no buttons (the pointer goes onto each badge a frame before
    # its click so the badge has time to appear while its slot is hovered): the badge on Orrin's footmen sends them to
    # Valeska (one stays: his last stack); Shift + the badge on her archers asks how many, Half sends 4; Alt + drag of her footmen onto his row
    # sends every footman back; the badge on his blade gives it to her (carried: her weapon slot is taken); Shift + the badge on her axe puts
    # it into his backpack; Escape ends the exchange.
    @{ Name = 'game-exchange-gestures'; App = 'EternalWars.Game'; Frames = 70; Map = $exchangeMap
       Input = '3:key:Enter;10:key:Right;16:move:64,800;17:move:24,769;18:click:24,769;24:move:938,800;25:move:899,769;26:hold:Shift,4;27:click:899,769;32:press:Half;35:press:Send;39:expect:Troops 5   ·;40:hold:Alt,6;41:drag:@9 | Footman>@—#2;48:move:472,272;49:move:448,256;50:click:448,256;54:expect:Backpack 1/50;56:move:1046,272;57:move:1022,256;58:hold:Shift,4;59:click:1022,256;62:expect:Backpack 2/50;64:key:Escape' },
    # The exchange in a town (HXS-6): Orrin walks into Castlebridge and into the garrison; Escape, Valeska is picked in the hero list and walks
    # in; the bottom bar's Exchange (X) opens the exchange screen, Valeska on the left and Orrin, whose army is the garrison, on the right.
    # Alt + → gives her army to the garrison (one creature stays), Shift + → her axe; Ctrl + Z reverts both; Ctrl + ← gives her the whole
    # garrison and Orrin's blade and band; Escape ends the exchange and the town screen shows again, Escape leaves it.
    @{ Name = 'game-town-exchange'; App = 'EternalWars.Game'; Frames = 104; Map = $townExchangeMap
       Input = '3:key:Enter;12:key:Up;26:press:Orrin into the garrison;32:key:Escape;36:press:Valeska;40:key:Left;46:key:Up;62:key:X;66:click:@8 | Archer;69:expect:Archer   10 → 18;70:expect:Archer   8 → 0;71:key:Alt+Right;75:key:Shift+Right;79:key:Ctrl+Z;83:key:Ctrl+Left;87:expect:Troops 0;90:key:Escape;98:key:Escape' },
    # The hero screen's army bar (ADR-294): Tab selects Orrin, H opens his screen; the pikemen dragged to an empty slot; Ctrl + drag moves one
    # archer; Alt + click spreads the archers; a right click on a stack opens its information.
    @{ Name = 'game-hero-armies'; App = 'EternalWars.Game'; Frames = 70; Map = $townsMap
       Input = '3:key:Enter;8:key:Tab;12:key:H;20:drag:@20 | Pikeman>@—#1;30:hold:Ctrl,6;31:drag:@10 | Archer>@—#1;42:hold:Alt,4;43:click:@9 | Archer;54:rclick:@20 | Pikeman;64:key:Escape' },
    # The procedural panel style on trial (BevelFrame): the sample screen alone, with the dark gradient, uniform black, and black 60 % transparent.
    @{ Name = 'ui-style-sample'; App = 'EternalWars.Game'; Frames = 12; Args = @('--ui-sample'); Input = '' },
    @{ Name = 'ui-style-sample-black'; App = 'EternalWars.Game'; Frames = 12; Args = @('--ui-sample=black'); Input = '' },
    @{ Name = 'ui-style-sample-clear'; App = 'EternalWars.Game'; Frames = 12; Args = @('--ui-sample=clear'); Input = '' },
    # Haven's style frame (ADR-294, step 0): the greybox scene after key_haven-1 with its light, fog and grading, rendered alone.
    @{ Name = 'town-style-frame-haven'; App = 'EternalWars.Game'; Frames = 8; Scene = 'res://shared/scenes/towns/haven.tscn'; Input = '' },
    # Quests (ADR-127, ADR-128): the Seer's Hut, Quest Guard and Quest Gate shapes; the hero walks into the hut and completes its first stage, the next one shows; Q opens the
    # quest log, Q closes it.
    @{ Name = 'game-quests'; App = 'EternalWars.Game'; Frames = 64; Map = $questsMap
       Input = '3:key:Enter;12:key:Up;20:key:Up;25:expect:+1000 Gold;26:click:@Complete;29:press:Confirm;34:click:@OK;40:key:Q;46:expect:+5000 experience;52:key:Q' },
    # Compare both answers before confirmation, then inspect the new stage and jump to the remembered entrance.
    @{ Name = 'game-quest-card-720p'; App = 'EternalWars.Game'; Frames = 76; Map = $questsMap; Resolution = '1280x720'
       Input = '3:key:Enter;12:key:Up;20:key:Up;25:expect:Choice required;26:press:Not now;29:expect:+1000 Gold;31:press:Complete;34:expect:Confirm  ·  Complete;36:press:Confirm;41:press:OK;47:key:Q;52:expect:Requirements;52:expect:Reward;52:expect:Failed;52:expect:+5000 experience;58:press:Show on map;67:key:Q;72:key:Escape' },
    # Blue defers the first stage, Red claims it, then Blue sees its failed offer without the second proposal.
    @{ Name = 'game-quest-rival'; App = 'EternalWars.Game'; Frames = 162; Map = $questsMap
       Input = (@('3:key:Enter','12:key:Up','20:key:Up','26:press:Not now','29:press:Confirm','34:key:Down','39:key:Left','44:press:End turn','48:key:Enter') +
           (0..4 | ForEach-Object { "$(56 + 5 * $_):key:Left" }) + (0..4 | ForEach-Object { "$(81 + 5 * $_):key:Up" }) +
           @('108:press:Complete','112:press:Confirm','118:press:OK','124:press:End turn','128:key:Enter','136:expect:completed this stage','138:press:Continue',
             '142:key:Q','149:expect:Failed  ·  1','149:expect:+1000 Gold','154:key:Q')) -join ';' },
    @{ Name = 'game-puzzle-720p'; App = 'EternalWars.Game'; Frames = 56; Map = $grailMap; Resolution = '1280x720'
       Input = '3:key:Enter;8:press:Obelisa;12:key:P;16:expect:0 / 2;19:key:P;23:key:Up;32:expect:Site visit;32:expect:1/2;34:press:Continue;40:key:P;46:expect:1 / 2;46:expect:50 / 100;51:key:Escape' },
    @{ Name = 'game-chest-card-hd'; App = 'EternalWars.Game'; Frames = 62; Map = $servicesMap; Resolution = '1920x1080'
       Input = '3:key:Enter;8:press:Chester;12:key:Up;20:press:End turn;22:expect:Choice required;22:expect-no:can still move;24:press:Experience;28:expect:Confirm  ·  Experience;30:press:Gold;34:expect:Confirm  ·  Gold;34:expect:experience for Chester;38:press:Confirm;42:press:Delve;46:key:Up;54:expect:per day;55:press:Leave;58:press:Confirm' },
    # Turn-start messages (EVT-2 f): Blue's player event reveals Grimhollow and says so, the camera moves there; Enter closes it; the town
    # event's message for Castlebridge moves the camera to the town; OK closes each.
    @{ Name = 'game-turn-start-camera'; App = 'EternalWars.Game'; Frames = 40; Map = $turnStartMap
       Input = '3:key:Enter;16:click:@OK;30:click:@OK' },
    # Random placeholders and bans (ADR-126): the new-game screen offers Blue a faction for its random town, its crest "?" (ADR-225); the 2 × 4
    # crest panel opens and Dungeon is picked; the game starts with Castlebridge a Dungeon town, Blue's hero a Dungeon hero and the random monsters drawn.
    @{ Name = 'game-placeholders'; App = 'EternalWars.Game'; Frames = 30; Map = $placeholdersMap
       Input = '5:click:@?;9:click:@Dungeon;13:click:@Start' },
    # A random map (ADR-086, ADR-201): filter the combined browser to Random maps, Duel, Necropolis, its first hero and the Skeleton tier-1 dwelling for Blue,
    # Start (Red is a computer player), K, end the turn so the computer plays its turn.
    @{ Name = 'game-random-map'; App = 'EternalWars.Game'; Frames = 145
       Input = '4:press:All maps;6:choose:Random maps;8:click:@Duel;12:click:@?;16:click:@Necropolis;20:click:@Random;24:click:@Morthal;28:click:@Random;32:choose:Skeleton;40:click:@Start;42:wait:Generating the map;58:key:K;68:key:Escape;74:press:End turn;78:key:Enter' },
    # The random-map setup at 720p: generation settings sit apart from labeled seats; Details reveals advanced rules and the debug seed.
    @{ Name = 'game-random-map-setup'; App = 'EternalWars.Game'; Frames = 30; Resolution = '1280x720'
       Input = '4:press:All maps;6:choose:Random maps;8:click:@Free for all;12:expect:Generation settings;14:expect:Controlled by;16:click:@Details;18:expect:Advanced rules;20:expect:Seed;24:click:@Details' },
    # The same setup at the normal HD size; the groups keep their labels and stay within the new-game screen.
    @{ Name = 'game-random-map-setup-hd'; App = 'EternalWars.Game'; Frames = 30; Resolution = '1920x1080'
       Input = '4:press:All maps;6:choose:Random maps;8:click:@Free for all;12:expect:Generation settings;14:expect:Controlled by;16:click:@Details;18:expect:Advanced rules;20:expect:Seed;24:click:@Details' },
    # The combined map browser opens with a cached terrain preview and setup summary; its category filter narrows the same searchable list.
    @{ Name = 'game-new-game-browser'; App = 'EternalWars.Game'; Frames = 24; Resolution = '1920x1080'
       Input = '4:expect:All maps;6:expect:Demo Valley;8:expect:Victory: defeat every opponent;10:press:All maps;12:choose:Arenas;14:expect:Four Banners;16:expect:Day 1 is preparation;17:press:Arenas;19:choose:All maps;22:expect:All maps' },
    # A shipped map file (ADR-759) is found in the list by its name and started. Its two opening messages are read and the turn is ended; the
    # computer players' battles in the fog open no report (ADR-760), so the next day comes by itself.
    @{ Name = 'game-shipped-map-file'; App = 'EternalWars.Game'; Frames = 110
       Input = '6:press:Shattered Coast;12:expect:Shattered Coast;16:click:@Start;30:expect:There was one coast here once;32:press:Next;38:expect:The islanders wade;40:press:OK;48:press:End turn;52:key:Enter;106:expect:M1 W1 D2;106:expect-no:Return to the map' },
    # A real click must reach Start above the status bar with Details expanded at the minimum height.
    @{ Name = 'game-new-game-start-720p'; App = 'EternalWars.Game'; Frames = 36; Resolution = '1280x720'
       Input = '4:expect:All maps;6:expect:Controlled by;8:click:@Details;12:expect:Advanced rules;14:click:@Turn timer;18:expect:Seed;21:click:@Start;32:expect:End turn' },
    # Arena setup at 720p and HD: the shared player columns sit beside match length, win condition and allowed choices.
    @{ Name = 'game-arena-setup'; App = 'EternalWars.Game'; Frames = 30; Resolution = '1280x720'
       Input = '4:press:All maps;6:choose:Arenas;8:click:@Four Banners;12:expect:Match length;14:expect:Day 1 is preparation;16:expect:Win condition;18:expect:Allowed choices;20:expect:starting heroes are map-fixed' },
    @{ Name = 'game-arena-setup-hd'; App = 'EternalWars.Game'; Frames = 30; Resolution = '1920x1080'
       Input = '4:press:All maps;6:choose:Arenas;8:click:@Four Banners;12:expect:Match length;14:expect:Day 1 is preparation;16:expect:Win condition;18:expect:Allowed choices;20:expect:starting heroes are map-fixed' },
    # A random map made off the main thread (ADR-540): Eight kingdoms, Start; the box over the screen says the map is being made, with the
    # seconds so far and Cancel; Cancel gives it up (said under Start); Start again, the script waits for the map, and the game starts.
    @{ Name = 'game-random-map-wait'; App = 'EternalWars.Game'; Frames = 400
       Input = '4:press:All maps;6:choose:Random maps;8:click:@Eight kingdoms;12:click:@Start;16:expect:Generating the map;20:click:@Cancel;24:expect:The map was not made;28:click:@Start;30:wait:Generating the map;36:expect:End turn' },
    # The players of a random map (ADR-225): Free for all's four, Red removed with its "−" (Yellow and Green move up a place with their colours),
    # Blue's swatch swapped with Green's, "+" adds a fourth player in the first free colour (Red); Hard pressed, then Start: the first player plays
    # in green and is called Green.
    @{ Name = 'game-new-game-players'; App = 'EternalWars.Game'; Frames = 120
       Input = '4:press:All maps;6:choose:Random maps;8:click:@Free for all;12:press:Remove Red;16:click:@Colour Blue;20:click:@Green;24:press:Add a player;26:click:@Details;28:click:@Hard;32:click:@Start;34:wait:Generating the map' },
    # Tournament setup at 720p and HD: generated-template choices appear beside the shared match summary, with restrictions in their own group.
    @{ Name = 'game-tournament-setup-720p'; App = 'EternalWars.Game'; Frames = 30; Resolution = '1280x720'; Seed = 1
       Input = '4:press:All maps;6:choose:Tournaments;8:click:@Twin Vales Small;12:expect:Match length;14:expect:Win condition;16:expect:Allowed choices;18:expect:Tournament restrictions;20:expect:one hero each;22:expect:starting bonuses' },
    @{ Name = 'game-tournament-setup-hd'; App = 'EternalWars.Game'; Frames = 30; Resolution = '1920x1080'; Seed = 1
       Input = '4:press:All maps;6:choose:Tournaments;8:click:@Twin Vales Small;12:expect:Match length;14:expect:Win condition;16:expect:Allowed choices;18:expect:Tournament restrictions;20:expect:one hero each;22:expect:starting bonuses' },
    # A tournament (ADR-366): filter the combined browser to Tournaments, Twin Vales Small, the length a week longer (21 days, 3 weeks), then a step shorter at a
    # time down to 1 day, Start: the last day's notice, "Last day before the battle" by the date and "Hero 1/1" on the hero card.
    @{ Name = 'game-tournament-setup'; App = 'EternalWars.Game'; Frames = 130; Seed = 1
       Input = ((@('6:press:All maps', '8:choose:Tournaments', '10:click:@Twin Vales Small', '14:press:Longer') + (0..13 | ForEach-Object { "$(18 + 2 * $_):press:Shorter" }) + @('50:click:@Start', '52:wait:Generating the map')) -join ';') },
    # A one-day tournament against the computer (ADR-366) played to the end: Blue reads the last day's notice and ends its only building day, the battle opens by itself on
    # day 2 (retreat and surrender greyed out, the first prompt saying why), quick combat, the battle's result, the result screen (the
    # tournament's length, not ranked), then "Play again".
    @{ Name = 'game-tournament'; App = 'EternalWars.Game'; Frames = 270; Seed = 1
       Input = ((@('6:press:All maps', '8:choose:Tournaments', '10:click:@Twin Vales Small') + (0..12 | ForEach-Object { "$(14 + 2 * $_):press:Shorter" }) + @('44:click:@Start', '46:wait:Generating the map', '97:press:Continue', '100:press:End turn', '104:key:Enter', '150:key:Q', '185:key:Enter', '215:press:Play again')) -join ';') },
    # A hot-seat tournament (ADR-366): Red made Human, two days. Each turn opens behind the hand-over screen (Blue's taken by its button, the
    # rest by Enter), then shows only its player's zone and the countdown; each person's last day opens with the notice, the battle on day 3 is
    # the two people's (its deployment step, then quick combat), and the result screen.
    @{ Name = 'game-tournament-hot-seat'; App = 'EternalWars.Game'; Frames = 380; Seed = 1
       Input = ((@('6:press:All maps', '8:choose:Tournaments', '10:click:@Twin Vales Small', '14:click:@Computer', '18:choose:Human') + (0..11 | ForEach-Object { "$(22 + 2 * $_):press:Shorter" }) + @('48:click:@Start', '50:wait:Generating the map', '70:press:Start Blue''s turn', '80:press:End turn', '84:key:Enter', '100:key:Enter', '110:press:End turn', '114:key:Enter', '130:key:Enter', '140:press:Continue', '144:press:End turn', '148:key:Enter', '165:key:Enter', '175:press:Continue', '179:press:End turn', '183:key:Enter', '245:key:Q', '285:key:Enter')) -join ';') },
    # A week's tournament against the computer (ADR-366): Blue ends seven days while the computer builds up; the computer's fights in its zone
    # are shown on no screen; the last day's notice, then on day 8 the battle with the computer's grown army, greyed retreat and surrender, the result screen.
    @{ Name = 'game-tournament-week'; App = 'EternalWars.Game'; Frames = 440; Seed = 1
       Input = ((@('6:press:All maps', '8:choose:Tournaments', '10:click:@Twin Vales Small') + (0..6 | ForEach-Object { "$(14 + 2 * $_):press:Shorter" }) + @('40:click:@Start', '42:wait:Generating the map') + (0..6 | ForEach-Object { "$(80 + 30 * $_):press:End turn;$(84 + 30 * $_):key:Enter" }) + @('257:press:Continue', '320:key:Q', '360:key:Enter')) -join ';') },
    # Startup settings persist across Escape and reopening. Load still opens the saves tab.
    @{ Name = 'game-start-settings'; App = 'EternalWars.Game'; Frames = 61; MainMenu = $true; Resolution = ''
       Input = '8:click:@Settings;14:click:@Sound;19:click:@Mute all sound;24:press:Apply;29:key:Escape;35:click:@Settings;40:click:@Sound;47:press:Close (Esc);53:press:Load' },
    # Translated LAN controls still leave the address input and host actions reachable.
    @{ Name = 'game-lan-pseudo'; App = 'EternalWars.Game'; Frames = 32; MainMenu = $true; Settings = '{ "interface": { "language": "pseudo" } }'
       Input = '5:press:⟦Mültîplåýér····⟧;16:expect:Höšt å gåmé;23:press:⟦Jöîñ··⟧' },
    # Live LAN saves start disabled. Inspect the host's disclosure option before and after the click (ADR-638).
    @{ Name = 'game-lan-save-option'; App = 'EternalWars.Game'; Frames = 32; MainMenu = $true
       Input = '5:press:Multiplayer;15:expect:Allow client saves;20:click:@Allow client saves during play (reveals the full map)' },
    # Multiplayer groups hosting separately from discovery at 720p; the host lobby marks its local seat and keeps chat beside setup.
    @{ Name = 'game-multiplayer-browser'; App = 'EternalWars.Game'; Frames = 24; MainMenu = $true; Resolution = '1280x720'
       Input = '5:press:Multiplayer;10:expect:Host a game;12:expect:Find a game;14:expect:Address;16:expect:Looking for games' },
    @{ Name = 'game-multiplayer-host-lobby'; App = 'EternalWars.Game'; Frames = 32; MainMenu = $true; Resolution = '1280x720'
       Input = '5:press:Multiplayer;10:press:Host a game;20:expect:host);22:expect:You host.;24:expect:Players;26:expect:Write to the other players' },
    # The main menu (ADR-101, ADR-163) over its picture: Leaderboard opens, Escape returns; "Watch a replay" (ADR-164) opens the Replays and
    # Saves tabs, Saves, Escape back to the main menu; New game, Enter on Start. Pressed by name: Continue has the focus when there is a
    # save, New game when not.
    @{ Name = 'game-main-menu'; App = 'EternalWars.Game'; Frames = 69; MainMenu = $true
       Input = '3:press:Leaderboard;12:key:Escape;18:press:Watch a replay;25:click:@Saves;31:key:Escape;37:press:New game;47:key:Enter' },
    # Select a replay and a save in turn. Switching tabs must clear the first preview.
    @{ Name = 'game-record-list-720p'; App = 'EternalWars.Game'; Frames = 46; MainMenu = $true; Resolution = '1280x720'; SeedSaveReplay = $replayFile
       Input = '3:press:Watch a replay;8:click:640,212;10:click:@Details;12:expect:Map: Demo Valley;12:expect:Player: Blue;12:expect:Day: Month 1, Week 1, Day 5;12:expect:Time:;12:expect:Compatibility: Supported header;14:click:@Saves;17:expect:Select an entry;19:click:640,212;21:press:Details;24:expect:Map: Demo Valley;24:expect:Header compatibility is checked here;26:press:Delete;29:expect:Delete “smoke” permanently?;31:press:Cancel;35:press:Delete;39:press:Delete permanently;43:expect:Deleted.;43:expect:Select an entry' },
    @{ Name = 'game-record-list-hd'; App = 'EternalWars.Game'; Frames = 28; MainMenu = $true; Resolution = '1920x1080'; SeedSaveReplay = $replayFile
       Input = '3:press:Watch a replay;8:click:960,392;10:click:@Details;12:expect:Map: Demo Valley;12:expect:Player: Blue;12:expect:Day: Month 1, Week 1, Day 5;12:expect:Time:;12:expect:Compatibility: Supported header;14:click:@Saves;17:expect:Select an entry;19:click:960,392;21:press:Details;24:expect:Map: Demo Valley;24:expect:Header compatibility is checked here' },
    # Local victory (ADR-681) from both sides of a hot-seat day. Verify the chart, turn counts, named overwrite, ranking and stored replay.
    @{ Name = 'game-result-victory'; App = 'EternalWars.Game'; Frames = 100; Map = $victoryMap; Resolution = '1280x720'
       Input = '3:key:Enter;10:press:End turn;14:key:Enter;21:key:Enter;26:press:End turn;30:key:Enter;37:expect:Victory;37:expect:Blue;37:expect:points;39:click:@Army strength;43:expect:Red;45:click:@Statistics;49:expect:Turns;51:press:Save replay;55:expect:Replay saved as;57:press:Save replay;60:expect:Replace “Two Towns day 2”;62:press:Cancel;66:press:Enter the ranking;70:expect:Victory on day 2;73:press:Main menu;78:press:Leaderboard;83:expect:Victory on day 2;85:press:Watch;96:expect:Day 2 / 2' },
    # Red wins the same objective as a computer. Watch directly without writing a replay.
    @{ Name = 'game-result-defeat'; App = 'EternalWars.Game'; Frames = 106; Map = $defeatMap; Resolution = '1920x1080'
       Input = '3:key:Enter;10:press:End turn;14:key:Enter;78:expect:Defeat;78:expect:Blue;78:expect:Winners: Red;80:click:@Statistics;84:expect:Turns;87:press:Watch replay;99:expect:Play from here' },
    # The existing name and preview appear before either replacing or deleting a manual save.
    @{ Name = 'game-record-confirm'; App = 'EternalWars.Game'; Frames = 48; Map = $townsMap; Resolution = '1280x720'
       Input = '3:key:Enter;8:key:F10;11:click:390,467;14:text:night;17:press:Save;21:click:640,232;24:press:Save;27:expect:Replace “night” with the current game?;28:expect:Map: Two Towns;30:press:Cancel;34:press:Delete;37:expect:Delete “night” permanently?;40:press:Delete save;44:expect:Deleted.' },
    # The person's records (ADR-491) under Leaderboard: the achievements (none earned in a fresh run: its records are its own, beside its
    # saves), then the lifetime statistics.
    @{ Name = 'game-records'; App = 'EternalWars.Game'; Frames = 26; MainMenu = $true
       Input = '3:press:Leaderboard;8:expect:No victories recorded yet.;10:click:@Achievements (0/20);14:expect:Victories 0 / 0;18:click:@Statistics;22:expect:Fastest victory' },
    # The pseudo-language (ADR-496), chosen in the settings: the main menu's keyed lines accented, a third longer and bracketed; the scenario
    # names the buttons and tabs as shown. The leaderboard, its achievements (a line made with arguments) and its statistics.
    @{ Name = 'game-pseudo'; App = 'EternalWars.Game'; Frames = 26; MainMenu = $true; Settings = '{ "interface": { "language": "pseudo" } }'
       Input = '3:press:⟦Léådérböård····⟧;10:click:@⟦Åçhîévéméñtš (0/20)····⟧;18:click:@⟦Štåtîštîçš····⟧' },
    # The language picker over the settings' tabs (ADR-773), before a game: Russian (the headings in the body's bold), the main menu in Russian, then German
    # and the new-game screen. The scenario names the buttons in the language they are shown in.
    @{ Name = 'game-language'; App = 'EternalWars.Game'; Frames = 62; MainMenu = $true
       Input = '3:press:Settings;8:click:@English;13:choose:Русский;17:expect:Применить;19:click:@Звук;24:press:Применить;28:key:Escape;32:expect:Новая игра;34:press:Настройки;39:click:@Русский;43:choose:Deutsch;47:press:Anwenden;51:key:Escape;54:press:Neues Spiel;60:expect:Neues Spiel' },
    # A campaign (ADR-241, ADR-242): Campaign in the main menu, Border Watch at Normal, the first map's intro (the prologue, ADR-474), then its
    # story line by line (Next, OK), its three day-1 hints (OK) and the end of Blue's first turn.
    @{ Name = 'game-campaign'; App = 'EternalWars.Game'; Frames = 95; MainMenu = $true
       Input = '3:press:Campaign;10:press:Start;17:press:Start the map;40:press:Next;47:press:OK;53:press:OK;59:press:OK;65:press:OK;73:press:End turn;77:key:Enter' },
    # The prologue (ADR-474): Prologue in the main menu, its intro, the story (Next, OK) and the three day-1 hints (OK), then Maren two steps east
    # onto the road's first hint cell: the hint on piles and mines is shown.
    @{ Name = 'game-prologue'; App = 'EternalWars.Game'; Frames = 85; MainMenu = $true
       Input = '3:press:Prologue;10:press:Start the map;30:press:Next;36:press:OK;42:press:OK;48:press:OK;54:press:OK;60:key:Right;68:key:Right' },
    # The prologue with the hints turned off in the settings (ADR-474): the story is shown, no hint; the same two steps east show none.
    @{ Name = 'game-prologue-no-hints'; App = 'EternalWars.Game'; Frames = 70; MainMenu = $true; Settings = '{ "interface": { "hints": false } }'
       Input = '3:press:Prologue;10:press:Start the map;30:press:Next;36:press:OK;44:key:Right;52:key:Right' },
    # The viewer on a recorded computer game (the sim's demo record, 4 days): pause at once, Fast, next day three times (day 4), next turn (Red's,
    # with the battle against the wolves), Normal, play: Red walks, the computer's battle plays move by move; skip to its result, which closes
    # by itself, then the replay plays to its end.
    @{ Name = 'game-replay-viewer'; App = 'EternalWars.Game'; Frames = 130; Replay = $replayFile
       Input = '3:key:Space;6:click:@Normal;9:choose:Fast;12:press:Next day;16:press:Next day;20:press:Next day;24:press:Next turn;28:click:@Fast;31:choose:Normal;34:key:Space;90:press:Skip to the result' },
    # Pause on Sandro's battle. The viewer can change presentation and continue the report, never give orders.
    @{ Name = 'game-battle-pad-replay'; App = 'EternalWars.Game'; Frames = 151; Replay = $replayFile
       Input = '3:key:Space;6:click:@Normal;9:choose:Fast;12:press:Next day;16:press:Next day;20:press:Next day;24:press:Next turn;28:click:@Fast;31:choose:Normal;34:key:Space;80:key:Space;84:joy:DpadUp;87:expect-focus:Combat settings;89:joy:A;92:expect-focus:Normal;94:joy:B;97:expect-focus:Combat settings;99:joy:B;102:key:Space;106:press:Skip to the result;115:expect:Continue replay;116:joy:A;123:expect:Play from here' },
    # The same day/event playback and separate takeover branch fit both the windowed minimum and the normal HD window.
    @{ Name = 'game-replay-controls-720p'; App = 'EternalWars.Game'; Frames = 28; Replay = $replayFile; Resolution = '1280x720'
       Input = '3:key:Space;5:expect:Previous event;7:expect:Next event;9:expect:Day 1 / 5;12:expect:Take over from here as a separate game;15:expect:Play from here;15:expect:command 1 of;16:press:Next event;20:expect:command 2 of;21:press:Previous event;26:expect:command 1 of' },
    @{ Name = 'game-replay-controls-hd'; App = 'EternalWars.Game'; Frames = 28; Replay = $replayFile; Resolution = '1920x1080'
       Input = '3:key:Space;5:expect:Previous event;7:expect:Next event;9:expect:Day 1 / 5;12:expect:Take over from here as a separate game;15:expect:Play from here;15:expect:command 1 of;16:press:Next event;20:expect:command 2 of;21:press:Previous event;26:expect:command 1 of' },
    # Switch reconstruction on a live map, enter a different 3D scene, return and restore the fixed preset.
    @{ Name = 'game-map-scaling'; App = 'EternalWars.Game'; Frames = 92; Map = $townsMap
       Settings = '{"interface":{"scaling":"Fixed"}}'
       Input = '3:key:Enter;10:key:F10;13:click:@Graphics;16:wheel:down,6,850,520;20:click:@Fixed;23:choose:Dynamic (FSR 2);26:expect:Dynamic (FSR 2);28:press:Apply;32:key:Escape;40:key:T;51:key:Escape;61:key:F10;64:click:@Graphics;66:wheel:up,18,850,520;68:wheel:down,6,850,520;72:click:@Dynamic (FSR 2);75:choose:Fixed;78:expect:Fixed;80:press:Apply;84:key:Escape' },
    # A saved cap overrides the debug default. Graphics reset restores Unlimited and the choice survives reopening.
    @{ Name = 'game-fps-limit'; App = 'EternalWars.Game'; Frames = 35; MainMenu = $true; Resolution = '1280x720'
       Settings = '{"interface":{"fpsLimit":60}}'
       Input = '3:press:Settings;7:expect:FPS limit;7:click:@60 FPS;10:choose:120 FPS;13:expect:120 FPS;14:press:Apply;18:key:Escape;21:press:Settings;25:expect:120 FPS;26:click:@Reset category;29:expect:Unlimited;32:key:Escape' },
    # Preferences can be configured before a game: Layout and Graphics show responsive illustrations, while each Reset only affects its category.
    @{ Name = 'game-preferences-720p'; App = 'EternalWars.Game'; Frames = 55; MainMenu = $true; Resolution = '1280x720'
       Settings = '{"interface":{"atmosphere":false}}'
       Input = '3:press:Settings;6:expect:Illustrative live preview;9:click:@Layout;12:expect:Effective UI scale: 100 %;12:expect:Standard layout;14:click:@Minimap on the right;17:choose:Mirrored: minimap on the left;20:expect:Mirrored layout;23:click:@Reset category;26:expect:Standard layout;29:click:@Graphics;32:expect:Atmosphere: Off;34:click:@Reset category;37:expect:Atmosphere: On;40:click:@Sound;43:expect:How loud the game plays;46:click:@Reset category;49:press:Apply;52:key:Escape' },
    @{ Name = 'game-preferences-hd'; App = 'EternalWars.Game'; Frames = 55; MainMenu = $true; Resolution = '1920x1080'
       Settings = '{"interface":{"atmosphere":false}}'
       Input = '3:press:Settings;6:click:@Layout;9:click:@100 %;12:choose:150 %;15:expect:Effective UI scale: 150 %;17:click:@Minimap on the right;20:choose:Mirrored: minimap on the left;23:expect:Mirrored layout;26:click:@Reset category;29:expect:Effective UI scale: 100 %;32:click:@Graphics;35:expect:Atmosphere: Off;37:click:@Reset category;40:expect:Atmosphere: On;43:click:@Sound;46:click:@Reset category;49:press:Apply;52:key:Escape' },
    # The F10 footer's Resume action stays in the same place across every preference category at both sizes. Inspect the actual autosave before switching tabs.
    @{ Name = 'game-menu-footer-720p'; App = 'EternalWars.Game'; Frames = 48; Map = $townsMap; Resolution = '1280x720'
       Input = '3:key:Enter;8:key:F10;11:expect:Resume;11:click:640,232;12:click:@Details;14:expect:Map: Two Towns;16:click:@Settings;19:expect:Resume;20:click:@Sound;23:expect:Resume;24:click:@Layout;27:expect:Resume;28:click:@Graphics;31:expect:Resume;32:click:@Battle;35:expect:Resume;38:click:@Reset category;42:press:Apply;46:key:Escape' },
    @{ Name = 'game-menu-footer-hd'; App = 'EternalWars.Game'; Frames = 48; Map = $townsMap; Resolution = '1920x1080'
       Input = '3:key:Enter;8:key:F10;11:expect:Resume;11:click:960,412;12:click:@Details;14:expect:Map: Two Towns;16:click:@Settings;19:expect:Resume;20:click:@Sound;23:expect:Resume;24:click:@Layout;27:expect:Resume;28:click:@Graphics;31:expect:Resume;32:click:@Battle;35:expect:Resume;38:click:@Reset category;42:press:Apply;46:key:Escape' },
    # A battle only the computer fights taken over (ADR-233): the same record and steps as game-replay-viewer, then Play from here in Red's battle
    # with the wolves: it starts again from its start with Red commanded by hand; quick combat, Enter on the result: back to the replay, paused.
    @{ Name = 'game-replay-take-over'; App = 'EternalWars.Game'; Frames = 130; Replay = $replayFile
       Input = '3:key:Space;6:click:@Normal;9:choose:Fast;12:press:Next day;16:press:Next day;20:press:Next day;24:press:Next turn;28:click:@Fast;31:choose:Normal;34:key:Space;88:press:Play from here;100:key:Q;118:key:Enter' },
    # A battle only the computer fought taken over (ADR-233): the record with Red a computer player (`sim record --computer`), the same steps; Red's
    # battle with the wolves was fought within its move, so Play from here starts it again from its start with Red commanded by hand; quick
    # combat, Enter on the result: back to the replay, paused.
    @{ Name = 'game-replay-computer-battle'; App = 'EternalWars.Game'; Frames = 130; Replay = $computerReplayFile
       Input = '3:key:Space;6:click:@Normal;9:choose:Fast;12:press:Next day;16:press:Next day;20:press:Next day;24:press:Next turn;28:click:@Fast;31:choose:Normal;34:key:Space;88:press:Play from here;100:key:Q;118:key:Enter' },
    # "Play from here" on the map (ADR-185): the same record paused, next day (Blue's day 2), back to day 1 by a click at the day slider's
    # start (ADR-309), next day again, Play from here: the viewer's bar goes, the game's
    # HUD comes with End turn; End turn passes to Red.
    @{ Name = 'game-replay-play-on'; App = 'EternalWars.Game'; Frames = 58; Replay = $replayFile
       Input = '3:key:Space;6:press:Next day;13:expect:Day 2 / 5;15:click:296,782;22:expect:Day 1 / 5;24:press:Next day;31:expect:Day 2 / 5;34:press:Play from here;46:press:End turn;50:key:Enter' },
    # A siege (ADR-106, ADR-109): step into the neutral Castle-level town; walls, gate, moat, towers and keep. The footman defends, the
    # ballista (Basic Ballistics; in colour in the timeline and the stack panel, ADR-553) shoots the upper wall, two more defend, quick combat
    # mid-animation (ADR-112 check), Enter on the result. The taken town's screen opens neither under the result nor after it.
    @{ Name = 'game-siege'; App = 'EternalWars.Game'; Frames = 150; Map = $siegeMap
       Input = '3:key:Enter;10:key:Up;62:key:D;72:click:962,181;90:key:D;100:key:D;125:key:Q;135:expect:Victory;135:expect-no:Growth;140:key:Enter;146:expect-no:Growth' },
    # Dwellings and caravans (ADR-054, ADR-073): visit a map dwelling and recruit the week, close; T, C opens the caravan window, hire
    # from the owned dwelling, Escape twice, end two turns (hot-seat) and look again: the footmen are in the garrison.
    @{ Name = 'game-dwelling-caravan'; App = 'EternalWars.Game'; Frames = 135; Map = $caravanMap; Resolution = '1280x720'
       Input = '3:key:Enter;10:key:Up;22:press:Recruit Pikeman;27:expect:Destination · Orrin;28:press:Week (16);33:press:Recruit;38:expect:0 available;40:click:@Close;46:key:T;54:key:C;62:press:Hire Footman;68:expect:Expected arrival · Day 2;69:press:Half;73:expect:4 of 9;74:press:Dispatch;79:expect:5 available;81:key:Escape;84:key:Escape;88:press:End turn;92:key:Enter;98:key:Enter;104:press:End turn;108:key:Enter;114:key:Enter;120:key:T;128:key:C' },
    # At minimum size a town recruit can join the visitor. Check the governor comparison and the blacksmith here too.
    @{ Name = 'game-town-services-720p'; App = 'EternalWars.Game'; Frames = 92; Map = $townServicesMap; Resolution = '1280x720'
       Input = '3:key:Enter;12:key:T;21:key:R;28:press:Base;34:press:Recruit Footman;40:press:Orrin;45:press:Half;49:expect:9 of 18;50:press:Recruit;56:expect:9 available;57:key:Escape;60:press:Governor: Orrin;67:expect:Appoint Ilya;70:key:S;77:expect:Owned by Orrin;81:key:Escape;86:key:Escape' },
    # Compare two serving governors, buy a missing machine, send a partial stack and fetch the water wheel's stock.
    @{ Name = 'game-town-services'; App = 'EternalWars.Game'; Frames = 113; Map = $townServicesMap; Resolution = '1920x1080'
       Input = '3:key:Enter;12:key:T;22:press:Governor: Orrin;28:expect:Expert;30:expect:Eastgate;32:press:Appoint Ilya;38:expect:Appoint Orrin;40:key:S;46:expect:Owned by Orrin;47:press:Buy Healing Tent;55:key:C;61:expect:+3 next Monday;62:click:@12 | Pikeman;69:press:Send Pikeman;75:expect:Eastgate garrison;76:press:Half;81:press:Dispatch;86:expect:Sent 6 Pikeman;88:press:Fetch supplies;94:expect:Treasury;95:press:Dispatch;102:expect:Incoming;105:key:Escape;109:key:Escape' },
    # The generated connections map in the editor (no fog): pan to the portal, the blue border guard, the blue keymaster, the garrison,
    # the red border gate and the red keymaster (frames 16, 49, 86, 109, 153, 172).
    @{ Name = 'editor-generated-connections'; App = 'EternalWars.MapEditor'; Frames = 175; Map = $connectionsMap
       Input = '5:hold:S,8;18:hold:A,19;38:hold:W,8;51:hold:S,18;70:hold:D,13;88:hold:D,10;99:hold:S,7;111:hold:D,8;120:hold:W,30;155:hold:W,10;166:hold:D,3' },
    # Information windows on the screens (ADR-154, ADR-178): the kingdom overview's town row, then its total, each closed with Escape before
    # the screen is. Then the town screen's tavern window (V, ADR-296): the Thieves' Guild (ADR-079) from its button, closed with Escape;
    # the first hero's information on Hire, then the second hero's portrait picked and its information on Hire, each closed with Escape,
    # then the tavern window and the
    # town screen.
    @{ Name = 'game-info-screens'; App = 'EternalWars.Game'; Frames = 88; Map = $townsMap
       Input = '3:key:Enter;10:key:K;16:rclick:320,435;18:expect:Pays;20:key:Escape;22:rclick:320,499;24:expect:Kingdom income;26:key:Escape;28:key:Escape;32:key:T;36:key:V;42:click:@Thieves'' guild;50:key:Escape;56:rclick:@Hire | 2500 gold;62:key:Escape;64:click:595,250;66:rclick:@Hire | 2500 gold;72:key:Escape;76:key:Escape;80:key:Escape' },
    # Hot-seat on the quests map (ADR-440): the two people's heroes stand close, so both know the seer's hut and the quest gate alike and a switch
    # keeps their figures and captions (the map view's kept objects; tools/perf-game.ps1 -Map counts them). Blue's turn, End turn: Red's view
    # with the same two objects and Red's own. The date follows to Blue's day 2.
    @{ Name = 'game-hot-seat-shared'; App = 'EternalWars.Game'; Frames = 70; Map = $questsMap
       Input = '3:key:Enter;10:press:End turn;14:key:Enter;30:press:End turn;34:key:Enter;47:expect:M1 W1 D2;50:press:End turn;54:key:Enter' },
    # Hot-seat with the pointer resting on Blue's dwelling: Z twice ends the turn, and Red reads neither how many Footmen wait for Blue nor
    # the answer to Blue's Space. The dwelling is named again, as Blue's, once the pointer moves.
    @{ Name = 'game-hot-seat-hover'; App = 'EternalWars.Game'; Frames = 56; Map = (Join-Path $PSScriptRoot 'smoke/flags.ewmap.json')
       Input = '3:key:Enter;10:key:Space;12:expect:Click a cell to plan a route first;14:move:675,417;20:expect:Footman waiting;22:key:Z;26:key:Z;34:expect:Red;34:expect-no:waiting;34:expect-no:Click a cell to plan a route first;34:expect-no:Creature dwelling' },
    # Saving and loading (ADR-058, ADR-196, ADR-232) on the caravans map (two people): F5 saves quick, a step visits the dwelling (its flag turns
    # blue), F9 loads the quick save back (the hero before the dwelling, its flag grey); F10, the name field, "smoke" and Save; End turn and the
    # hand-over to Red, whose turn's start is autosaved; the menu's Main menu; Continue loads the newest save (the autosave) through the
    # saved-game screen, Start; Main menu again, Load opens the save list over the main menu (no message left from the game), "smoke" picked and
    # loaded: the saved-game screen with both colours played here, Start: Blue's day 1 with the hero before the dwelling.
    @{ Name = 'game-save-load'; App = 'EternalWars.Game'; Frames = 170; Map = $caravanMap
       Input = '3:key:Enter;8:key:F5;12:key:Up;24:key:Escape;30:key:F9;40:key:F10;46:click:550,558;48:text:smoke;56:press:Save;60:key:Escape;64:press:End turn;68:key:Enter;76:key:Enter;84:key:F10;88:press:Main menu;98:press:Continue;112:press:Start;122:key:F10;126:press:Main menu;132:press:Load;138:click:800,326;140:expect:smoke;142:click:@Load#1;154:press:Start' },
    # Ember March (ADR-114): start, end the turn (the computer plays Red, then day 2 comes by itself), open
    # the town screen with its building tree, close it.
    @{ Name = 'game-ember-march'; App = 'EternalWars.Game'; Frames = 80; Map = $emberMap
       Input = '3:key:Enter;12:press:End turn;16:key:Enter;60:expect:M1 W1 D2;62:key:T;74:key:Escape' },
    # Inspector rows (ADR-114) on Ember March: Select, then in the Inspector (showing from the start) a Minor artifact pickup, the witch hut, the sphinx, the hero (artifacts).
    @{ Name = 'editor-inspector-objects'; App = 'EternalWars.MapEditor'; Frames = 38; Map = $emberMap
       Input = '3:click:@Select;9:click:600,176;16:click:612,350;23:click:985,462;30:click:378,247' },
    # The tools on a blank map: roads, a river, an object, the gate link tool. Then the map settings window's Week events tab (F7, ADR-084,
    # ADR-256): tick Conflux for the weekly events, switch the events off, undo both with the window's Undo, Escape closes it.
    @{ Name = 'editor-tools'; App = 'EternalWars.MapEditor'; Frames = 80
       Input = '3:click:@Road;6:click:700,600;9:click:740,600;12:click:@River;15:click:800,500;18:click:@Object;21:click:900,450;24:click:@LinkGates;27:click:900,450;30:click:1500,67;39:key:F7;42:click:@Week events;46:click:@conflux;50:click:@Week and month events;56:click:@Undo;62:click:@Undo;70:key:Escape' },
    # The height tools (ADR-182 g) on a blank map: radius 2, strength 8 (the spin boxes' up arrows), raise two strokes, lower one and undo
    # it; then highlands painted with Auto height on.
    # Then generate from a template (ADR-087): the Generate tab, Sylvan for Blue, Generate (Two against two at 128), then the Inspector and the
    # Generate tab again: the settings stay.
    @{ Name = 'editor-heights'; App = 'EternalWars.MapEditor'; Frames = 360
       Input = '3:click:@Height;5:click:183,271;7:click:183,271;9:click:196,304;10:click:196,304;11:click:196,304;12:click:196,304;13:click:196,304;14:click:196,304;17:drag:460,600,900,600;21:drag:460,620,900,620;26:click:@Raise;29:choose:Lower;33:drag:460,560,900,560;38:click:@Undo;42:click:@Terrain;45:click:@Highlands;48:click:400,400;59:click:@Generate;64:click:@Random;68:choose:sylvan;72:click:@Generate;74:wait:Generating the map;86:click:@Inspector;90:click:@Generate' },
    # The Generate tab's map made off the main thread (ADR-540): Generate; the tab says the map is being made, with the seconds so far, Generate
    # greyed and Cancel beside it; Cancel gives it up; Generate again, the script waits for the map, and it opens as a new map.
    @{ Name = 'editor-generate-wait'; App = 'EternalWars.MapEditor'; Frames = 400
       Input = '4:click:@Generate;8:click:@Generate;12:expect:Generating the map;14:click:@Cancel;18:expect:The map was not made;22:click:@Generate;24:wait:Generating the map;30:expect:Generated' },
    # The template editor (ADR-117) in the workspace's Template tab (EDIT-3): the tab, select the middle zone's card (its obelisk count, ADR-140),
    # add a treasure zone, drag it (on the grid, ADR-270), right-drag it onto start-1 to connect, Generate (off the main thread, ADR-274: the
    # graph stays usable while it runs).
    @{ Name = 'editor-template-editor'; App = 'EternalWars.MapEditor'; Frames = 60
       Input = '3:click:@Template;10:click:781,405;18:click:@+ Treasure;24:drag:600,510,740,600;30:rdrag:740,625,527,420;44:click:@Generate' },
    # The preview (ADR-274): Generate shows the new template's map in the Preview tab, its zones outlined and named, the template still open;
    # Open in map editor opens it in the Map tab.
    @{ Name = 'editor-template-preview'; App = 'EternalWars.MapEditor'; Frames = 140
       Input = '3:click:@Template;8:click:@Generate;120:click:@Open in map editor' },
    # Generate many (ADR-274): at 72×72, the Seeds tab's Generate many checks 20 seeds off the main thread; the tab fills with thumbnails,
    # each seed's checks and fairness, and their spread over the batch.
    @{ Name = 'editor-template-batch'; App = 'EternalWars.MapEditor'; Frames = 200
       Input = '3:click:@Template;6:click:@96×96;9:choose:72×72;12:click:@Seeds;15:click:@Generate many' },
    # Template fairness rules (ADR-550): open the shipped Eight kingdoms; with nothing selected the inspector shows its settings, the treasure
    # measure Advisory and the others Enforced; the Seeds tab's Generate many at its smallest size counts the maps kept with advisory notes.
    @{ Name = 'editor-template-fairness'; App = 'EternalWars.MapEditor'; Frames = 400
       Input = '3:click:@Template;8:click:@Shipped…;11:choose:Eight kingdoms;18:click:@Seeds;22:click:@Generate many' },
    # The template graph's selection and clipboard (ADR-270, ADR-271): pan up with the middle button, a marquee round start-1 and middle, Ctrl+C,
    # a click on empty ground, Ctrl+V pastes them there (new ids, the connection between them), Ctrl+D duplicates the pasted pair beside it;
    # the History tab, Ctrl+A, Delete removes every zone as one step, Ctrl+Z brings them back.
    @{ Name = 'editor-template-graph'; App = 'EternalWars.MapEditor'; Frames = 50
       Input = '3:click:@Template;6:mdrag:300,560,300,400;10:drag:420,190,800,320;14:key:Ctrl+C;17:click:680,420;21:key:Ctrl+V;26:key:Ctrl+D;31:click:@History;34:key:Ctrl+A;38:key:Delete;42:key:Ctrl+Z' },
    # Mirror tools (ADR-272): open the shipped Mirror duel (mirrored by an axis), add a treasure zone and press Mirror: its image comes in on the
    # other side with a dotted mirror line, both selected; the History tab shows the step.
    @{ Name = 'editor-template-mirror'; App = 'EternalWars.MapEditor'; Frames = 34
       Input = '3:click:@Template;8:click:@Shipped…;11:choose:Mirror duel;16:click:@+ Treasure;20:click:@Mirror;25:click:@History' },
    # The inspector's pickers and zone presets (ADR-273): add a treasure zone (its inspector: terrains, town types, presets), apply the
    # built-in Rich treasure, save it as a preset of the user's (Enter takes the proposed name), add a zone from that preset with + Preset.
    @{ Name = 'editor-template-presets'; App = 'EternalWars.MapEditor'; Frames = 44
       Input = '3:click:@Template;8:click:@+ Treasure;12:press:Apply preset;16:choose:Rich treasure;20:press:Save as preset…;25:key:Enter;29:click:@+ Preset;32:choose:My zone 1 (yours);38:click:@History' },
    # Template undo (EDIT-2, ADR-250): on the Template tab add a treasure zone and a junction, open the template's History under the graph;
    # Ctrl+Z twice undoes both (dim in the list), Ctrl+Y redoes the treasure zone; on the Map tab Undo is the map's (nothing to undo).
    @{ Name = 'editor-template-undo'; App = 'EternalWars.MapEditor'; Frames = 44
       Input = '3:click:@Template;8:click:@+ Treasure;12:click:@+ Junction;16:click:@History;20:key:Ctrl+Z;24:key:Ctrl+Z;28:key:Ctrl+Y;34:click:@Map;38:key:Ctrl+Z' },
    # Template files (ADR-250): a treasure zone makes the template unsaved ("Template*"); Save asks where (no file yet) and Enter saves it to
    # the scenario's templates folder; a junction, then a shipped template (Duel) asks over the unsaved work and "Don't save" opens it
    # read-only; Ctrl+S on the Template tab asks where to save a copy, and Enter saves it.
    @{ Name = 'editor-template-files'; App = 'EternalWars.MapEditor'; Frames = 60
       Input = '3:click:@Template;8:click:@+ Treasure;12:click:@Save;18:key:Enter;24:click:@+ Junction;28:click:@Shipped…;31:choose:Duel;36:click:@Don''t save;42:key:Ctrl+S;48:key:Enter' },
    # The Events tab (EVT-6) on the quests map: open the tab, pick the first event (its tree), then its first action (the node text).
    @{ Name = 'editor-events'; App = 'EternalWars.MapEditor'; Frames = 30; Map = $questsMap
       Input = '3:click:@Events;8:click:1096,170;14:click:1145,436' },
    # Typing in the Events tab outlives an edit made elsewhere (the panel is rebuilt after every edit): a new quest's proposal and id in
    # its form are still there after a tile is painted; so are an action's text changed and not applied, and a new variable's name.
    @{ Name = 'editor-events-typing'; App = 'EternalWars.MapEditor'; Frames = 108; Map = $questsMap
       Input = '3:click:@Events;8:click:@New ▾;12:choose:Quest (form)…;18:click:1300,403;21:text:mmm;26:click:1401,451;29:text:kkk;34:click:@Dirt;38:click:700,430;46:expect:mmm;47:expect:kkk;50:press:Cancel;56:click:1096,170;62:click:1145,466;66:wheel:down,6,1290,500;72:click:1300,490;75:text:qqq;80:click:1090,646;83:text:www;88:click:@Grass;92:click:740,430;100:expect:qqq;101:expect:www' },
    # Bans and placeholders (ADR-126) on the placeholders map: the map settings window's Bans tab, ban the first hero, undo it, close; Select,
    # the Inspector, the random town.
    @{ Name = 'editor-bans'; App = 'EternalWars.MapEditor'; Frames = 36; Map = $placeholdersMap
       Input = '3:key:F7;6:click:@Bans;10:click:@Agathe Sorrel (Haven, Magic);14:click:@Undo;17:key:Escape;21:click:@Select;27:click:420,300' },
    # The arena switch (ARN-2) on the arena map: the map settings window's Victory and loss tab (the arena note, the victory rows off), the
    # General tab, untick the switch, close: Problems, in the bottom region, says the combat place now does nothing.
    @{ Name = 'editor-arena'; App = 'EternalWars.MapEditor'; Frames = 26; Map = $arenaMap
       Input = '3:key:F7;6:click:@Victory and loss;10:click:@General;13:click:@Arena: a day to prepare, then one battle decides the game;17:key:Escape' }
    # The scenarios below find buttons by their text (press:) rather than by pixel.
    # Unique buildings (ADR-138, ADR-143): Orrin enters the Necropolis town, ticks a garrison and a hero stack for the Undead Transformer and
    # transforms them; Ilya enters the Sylvan town (Elder Grove: a line on the status bar, ADR-762, and a level-up). Stables and the
    # Marketplace screen (ADR-067): Gareth enters the Haven town (Stables: a line, still there in the town), then the HUD's Marketplace button.
    @{ Name = 'game-unique-buildings'; App = 'EternalWars.Game'; Frames = 106; Map = $uniqueMap
       Input = '3:key:Enter;10:key:Up;17:press:Undead Transformer;20:press:12 Pikeman;24:press:20 Footman;28:expect:Selected stacks · 2;30:press:Transform;34:expect:This conversion is permanent;35:key:Right;36:key:Enter;39:expect:Selected stacks · 0;40:key:Escape;42:key:Escape;45:press:Ilya;49:key:Up;60:expect:Ilya visits the Elder Grove;61:press:→ Basic;65:press:Confirm;73:key:Escape;79:press:Gareth;83:key:Up;93:expect:Gareth visits the Stables;93:expect-no:Continue;97:key:Escape;99:press:Marketplace' },
    # Cancel first, retain the two named armies and their selections, then explicitly convert.
    @{ Name = 'game-transform-720p'; App = 'EternalWars.Game'; Frames = 76; Map = $uniqueMap; Resolution = '1280x720'
       Input = '3:key:Enter;10:key:Up;20:press:Undead Transformer;25:press:12 Pikeman;29:press:20 Footman;34:press:Transform;41:expect:Hero · Orrin;42:key:Enter;47:expect:Selected stacks · 2;49:press:Transform;55:expect:This conversion is permanent;56:press:Convert;63:expect:Selected stacks · 0;68:key:Escape;72:key:Escape' },
    # Hover the University's left wing, leave for the HUD, then return. The entrance outline should frame the route sign.
    @{ Name = 'game-site-route'; App = 'EternalWars.Game'; Frames = 55; Map = $sitesMap
       Input = '3:key:Enter;8:press:Ulric;14:move:758,386;19:move:55,204;24:move:758,386;30:click:758,386;34:expect:Travel days;38:click:842,386;53:expect:The magic schools' },
    # Map sites (ADR-079, ADR-080, ADR-082, ADR-105, ADR-139): each hero steps north onto its site: the University's lessons, the War
    # Academy's, the Arena's choice, Pandora's Box, the Witch Hut, the Sphinx (the map's riddle, answered wrong: a right answer's 5000 experience would bring level-ups), the Sacrificial Altar, the Artifact Merchant.
    # At the Witch Hut, information windows on a decision prompt (ADR-178), in the middle of the screen (ADR-186): right-click the prompt
    # (the hut), then the skill offered. After Blue's turn Red's map sites: the Refugee Camp and the Cartographer (Buy reveals the surface, a line on the status bar).
    @{ Name = 'game-map-sites'; App = 'EternalWars.Game'; Frames = 244; Map = $sitesMap
       Input = '3:key:Enter;8:press:Ulric;12:key:Up;24:key:Escape;28:press:Wenda;32:key:Up;44:key:Escape;48:press:Lior;52:key:Up;60:press:+2 Attack;64:press:Confirm;68:press:Continue;71:press:Pella;75:key:Up;82:press:Open;86:press:Confirm;90:key:Escape;94:press:Hagan;98:key:Up;108:rclick:800,498;112:key:Escape;114:rclick:775,622;118:key:Escape;120:press:Leave;124:press:Confirm;127:press:Sefra;131:key:Up;138:press:A cave;142:press:Confirm;146:press:Continue;149:press:Mortis;152:key:Up;158:key:Escape;160:press:Bram;164:key:Up;176:key:Escape;180:press:End turn;184:key:Enter;188:press:Corin;192:key:Up;204:key:Escape;208:press:Tamsin;212:key:Up;224:press:Buy;228:press:Confirm;240:expect:reveals the surface;240:expect-no:Continue' },
    # The Grail (ADR-140): Obelisa visits the obelisk (notice), P opens the puzzle map and closes it; Spade digs (an empty hole), Digby digs up the
    # Grail; two turns later Digby carries it into Castlebridge (the Grail building's notice).
    # Object services and questions the map sites leave out (ADR-068, ADR-070, ADR-242, ADR-453): each hero steps north onto its object: the Hill
    # Fort's upgrades, the War Machine Factory, the map Tavern, an own Garrison, a Treasure Chest (Gold), a crystal vein's offer (Leave), then a
    # map event's two-line dialogue (Next, OK) that gives a full army paladins (the stacks to keep, Keep).
    @{ Name = 'game-object-services'; App = 'EternalWars.Game'; Frames = 172; Map = $servicesMap
       Input = '3:key:Enter;8:press:Fortis;12:key:Up;24:key:Escape;28:press:Mechan;32:key:Up;44:key:Escape;48:press:Tavo;52:key:Up;64:key:Escape;68:press:Gart;72:key:Up;84:key:Escape;88:press:Chester;92:key:Up;102:press:Gold;106:press:Confirm;110:press:Delve;114:key:Up;122:press:Leave;126:press:Confirm;130:press:Herald;134:key:Up;144:press:Next;150:press:OK;160:press:Keep' },
    @{ Name = 'game-grail'; App = 'EternalWars.Game'; Frames = 100; Map = $grailMap
       Input = '3:key:Enter;8:press:Obelisa;12:key:Up;21:press:Continue;24:key:P;30:expect:Pieces revealed;34:key:P;38:press:Spade;42:key:G;47:press:Continue;50:press:Digby;54:key:G;60:press:Continue;62:press:End turn;66:key:Enter;68:press:End turn;72:key:Enter;76:press:Digby;80:key:Up' },
    # Magic (ADR-110, ADR-121, ADR-122, ADR-123): Magus opens the second page to cast Detect Magic, then Bookless buys a spell book in the
    # second town's mage guild window (G).
    @{ Name = 'game-magic'; App = 'EternalWars.Game'; Frames = 86; Map = $magicMap
       Input = '3:key:Enter;8:press:Magus;12:key:Up;24:key:Escape;28:key:H;32:click:@Spell book;35:press:Next page;42:press:Detect Magic;45:expect:Detect Magic;45:click:@Report columns;48:expect:Source;48:expect:Last seen;48:press:Close;51:press:Close book;55:key:Escape;58:press:Bookless;62:key:Up;70:key:G;76:press:Buy a spell book;81:expect:Spell book (owned)' },
    # Inspect a battle-only spell without leaving the book or casting it. Check the right-page refusal at the minimum and at 1080p.
    @{ Name = 'game-spellbook-details-min'; App = 'EternalWars.Game'; Frames = 54; Map = $magicMap; Resolution = '1280x720'
       Input = '3:key:Enter;8:press:Magus;12:key:Up;24:key:Escape;28:key:H;32:click:@Spell book;36:rclick:@Bless III (5 mana);40:expect:Available in battle only;40:expect:5 mana;43:click:@Bless III (5 mana);47:expect:Available in battle only;47:expect:5 mana' },
    @{ Name = 'game-spellbook-details-1080'; App = 'EternalWars.Game'; Frames = 54; Map = $magicMap; Resolution = '1920x1080'
       Input = '3:key:Enter;8:press:Magus;12:key:Up;24:key:Escape;28:key:H;32:click:@Spell book;36:rclick:@Bless III (5 mana);40:expect:Available in battle only;40:expect:5 mana;43:click:@Bless III (5 mana);47:expect:Available in battle only;47:expect:5 mana' },
    # Battle magic (ADR-122, ADR-123) and surrender (ADR-081): Distant Vision on the computer mage, then Magus attacks it, casts Blind from the spell book (C, ADR-314), defends
    # until the AI has cast its spells, surrenders.
    @{ Name = 'game-battle-magic'; App = 'EternalWars.Game'; Frames = 196; Map = $magicMap
       ExpectedLog = 'Magus casts Blind'
       Input = '3:key:Enter;8:press:Magus;12:key:H;16:click:@Spell book;18:press:Distant Vision (5 mana);24:click:800,500;36:press:Close;40:key:Up;50:press:Close;56:key:Down;72:click:800,552;78:click:800,552;106:key:C;109:press:Next page;116:press:Blind;122:click:1213,386;132:key:D;142:key:D;152:key:D;180:press:Surrender' },
    # A field zone (ADR-149): the same battle, Darkness cast on the computer mage's stack and drawn over its cells, still there in round 2.
    @{ Name = 'game-battle-zone'; App = 'EternalWars.Game'; Frames = 210; Map = $magicMap
       ExpectedLog = 'Magus casts Darkness'
       Input = '3:key:Enter;8:press:Magus;12:key:H;16:click:@Spell book;18:press:Distant Vision (5 mana);24:click:800,500;36:press:Close;40:key:Up;50:press:Close;56:key:Down;72:click:800,552;78:click:800,552;106:key:C;109:click:1358,577;118:press:Darkness;122:click:1213,386;128:key:D;138:key:D;148:key:D;158:key:D;168:key:D;178:key:D;200:press:Surrender' },
    # A control spell (ADR-150): the same battle, Hypnotize cast on the computer mage's stack, which turns to Magus' colour and side until its turn
    # is over.
    @{ Name = 'game-battle-control'; App = 'EternalWars.Game'; Frames = 200; Map = $magicMap
       ExpectedLog = 'Magus casts Hypnotize'
       Input = '3:key:Enter;8:press:Magus;12:key:H;16:click:@Spell book;18:press:Distant Vision (5 mana);24:click:800,500;36:press:Close;40:key:Up;50:press:Close;56:key:Down;72:click:800,552;78:click:800,552;106:key:C;109:click:1358,577;118:press:Hypnotize;122:click:1213,386;128:key:D;138:key:D;148:key:D;158:key:D;168:key:D;184:press:Surrender' },
    # A two-click spell (ADR-151): the same battle, Teleport cast on Magus' footmen (first click), which land 8 cells on (second click); the Griffin then defends.
    @{ Name = 'game-battle-teleport'; App = 'EternalWars.Game'; Frames = 150; Map = $magicMap
       ExpectedLog = 'Teleport takes Footman across the field'
       Input = '3:key:Enter;8:press:Magus;12:key:H;16:click:@Spell book;18:press:Distant Vision (5 mana);24:click:800,500;36:press:Close;40:key:Up;50:press:Close;56:key:Down;72:click:800,552;78:click:800,552;106:key:C;109:press:Next page;115:press:Teleport;121:click:442,192;126:click:663,216;132:key:D' },
    # Each B backs out one layer. The same Griffin must still be able to cast Teleport from the first aim.
    @{ Name = 'game-battle-pad-spell'; App = 'EternalWars.Game'; Frames = 198; Map = $magicMap
       ExpectedLog = 'Teleport takes Footman across the field'
       Input = '3:key:Enter;8:press:Magus;12:key:H;16:click:@Spell book;18:press:Distant Vision (5 mana);24:click:800,500;36:press:Close;40:key:Up;50:press:Close;56:key:Down;72:click:800,552;78:click:800,552;106:key:C;109:press:Next page;115:press:Teleport;121:click:442,192;124:expect:click where Footman goes;126:click:@Combat settings;129:expect:Battle animations;131:joy:B;134:expect-focus:Combat settings;135:move:10,110;137:expect:click where Footman goes;138:joy:B;139:expect:Griffin to act;141:key:C;144:joy:B;147:expect-focus:Spell book;149:joy:A;152:expect-focus:Slow;153:joy:LeftShoulder;157:expect-focus:Bless;158:joy:RightShoulder;163:expect-focus:Slow;165:joy:DpadRight;168:joy:DpadDown;171:expect-focus:Teleport;173:joy:A;176:expect:click the stack;178:click:442,192;181:expect:click where Footman goes;183:click:663,216;191:key:D' },
    # A copy (ADR-152): the same battle, Mirror Image cast on Magus' footmen; the copy stands next to them; the Footman then defends.
    # Then the victory screen (ADR-103): quick combat beats the last enemy hero; the screen shows the score (nothing is pressed, so the
    # ranking and the replays folder stay as they are), the achievements the win earned (ADR-491; the run's records are its own), then the
    # army graph and the statistics table (ADR-490).
    @{ Name = 'game-battle-mirror'; App = 'EternalWars.Game'; Frames = 198; Map = $magicMap
       ExpectedLog = 'Magus casts Mirror Image'
       Input = '3:key:Enter;8:press:Magus;12:key:H;16:click:@Spell book;18:press:Distant Vision (5 mana);24:click:800,500;36:press:Close;40:key:Up;50:press:Close;56:key:Down;72:click:800,552;78:click:800,552;106:key:C;108:press:Next page;114:click:@Mirror Image (10 mana);118:expect:Mirror Image: click a target;120:click:442,192;132:key:D;150:key:Q;180:key:Enter;186:expect:Victory;188:click:@Army strength;194:click:@Statistics;197:expect:Turns' },
    # A deployment step and war machines on the field (ADR-076): the battle width (Tactics); drag and drop in the deployment step (ADR-155):
    # the 60 stack is dragged down the zone (carried at frame 61, placed at 62), the 20 stack is dropped outside the zone (refused, back in
    # its place at 68). Start, quick combat, then check Necromancy in the result.
    @{ Name = 'game-necromancy'; App = 'EternalWars.Game'; Frames = 128; Map = $necromancyMap
       Input = '3:key:Enter;10:key:Right;40:press:32;60:drag:412,240,345,530;66:drag:355,410,897,410;76:key:Enter;90:key:Q;115:expect:Undead raised;118:key:Enter' },
    # Cancel between motion and release. A subsequent empty click must not place the cancelled stack.
    @{ Name = 'game-battle-pad-deploy'; App = 'EternalWars.Game'; Frames = 116; Map = $necromancyMap
       ExpectedLog = 'The battle begins.'
       Input = '3:key:Enter;10:key:Right;40:press:32;54:move:412,240;57:expect:Skeleton ×60;60:drag:412,240,345,530;61:joy:B;65:click:345,530;68:move:412,240;71:expect:Skeleton ×60;74:click:412,240;77:key:Escape;80:click:345,530;83:move:412,240;86:expect:Skeleton ×60;89:drag:412,240,345,530;93:move:345,530;96:expect:Skeleton ×60;100:key:Enter' },
    # What ADR-148 had not seen, on the spells map (ADR-235), each with a fixed seed so its battle is the same every run.
    # Meteor Shower III's rubble: Pyro visits Emberkeep (the guild raises the spell to rank III), walks into the wolves and casts it on the
    # second wolf stack; stones lie on the free cells it hit.
    @{ Name = 'game-meteor-rubble'; App = 'EternalWars.Game'; Frames = 100; Map = $spellsMap; Seed = 1
       ExpectedLog = 'Meteor Shower leaves rubble'
       Input = '3:key:Enter;8:press:Pyro;12:key:Up;24:key:Escape;28:key:Down;36:key:Down;62:key:C;65:press:Next page;70:press:Meteor Shower;75:click:1171,225' },
    # Grave Whisper (its window), Ledger of Ages (next week, the Red heroes' armies), then Eavesdrop on Gloomhold (its buildings and garrison).
    @{ Name = 'game-adventure-intel'; App = 'EternalWars.Game'; Frames = 76; Map = $spellsMap; Seed = 1
       Input = '3:key:Enter;8:press:Seer;12:key:H;15:click:@Spell book;18:press:Grave Whisper (5 mana);26:press:Close;28:press:Ledger of Ages (10 mana);38:press:Close;42:press:Eavesdrop (8 mana);50:click:750,263;55:click:@Report columns;58:expect:Last seen;60:click:@town' },
    # Sort compact intelligence, expand its source and date columns without losing the order, then check both known Ledger subjects.
    @{ Name = 'game-intel-table-min'; App = 'EternalWars.Game'; Frames = 76; Map = $spellsMap; Seed = 1; Resolution = '1280x720'
       Input = '3:key:Enter;8:press:Seer;12:key:H;15:click:@Spell book;18:press:Grave Whisper (5 mana);21:expect:Grave Whisper;21:expect:Month 1, Week 1, Day 1;21:click:@Name ↑;23:expect:Name ↓;24:click:@Report columns;26:expect:Source;26:expect:Last seen;26:expect:Name ↓;26:press:Close;28:press:Ledger of Ages (10 mana);31:expect:Next week;31:expect:Artifacts · Raider;31:expect:Artifacts · Warlock;33:click:@Report columns;35:expect:Last seen;36:click:@Report columns;38:press:Close;42:press:Eavesdrop (8 mana);50:click:600,210;55:expect:Eavesdrop;55:click:@Report columns;58:expect:Last seen;60:click:@town' },
    @{ Name = 'game-intel-table-1080'; App = 'EternalWars.Game'; Frames = 76; Map = $spellsMap; Seed = 1; Resolution = '1920x1080'
       Input = '3:key:Enter;8:press:Seer;12:key:H;15:click:@Spell book;18:press:Grave Whisper (5 mana);21:expect:Grave Whisper;21:expect:Month 1, Week 1, Day 1;21:click:@Name ↑;23:expect:Name ↓;24:click:@Report columns;26:expect:Source;26:expect:Last seen;26:expect:Name ↓;26:press:Close;28:press:Ledger of Ages (10 mana);31:expect:Next week;31:expect:Artifacts · Raider;31:expect:Artifacts · Warlock;33:click:@Report columns;35:expect:Last seen;36:click:@Report columns;38:press:Close;42:press:Eavesdrop (8 mana);50:click:900,315;55:expect:Eavesdrop;55:click:@Report columns;58:expect:Last seen;60:click:@town' },
    # The computer's battle magic: Medic attacks Warlock and defends; Warlock casts Bless, Slow, Resurrection and Haste (the godot.log's
    # "battle log:" lines); Medic casts Resurrection on the archers in round 3.
    @{ Name = 'game-ai-spells'; App = 'EternalWars.Game'; Frames = 310; Map = $spellsMap; Seed = 1
       Input = '3:key:Enter;8:press:Medic;12:key:Right;36:key:D;46:key:D;56:key:D;66:key:D;76:key:D;86:key:D;96:key:D;106:key:D;116:key:D;118:key:C;120:press:Resurrection (25 mana);124:click:380,386;136:key:D;146:key:D;156:key:D;166:key:D;176:key:D;186:key:D;196:key:D;206:key:D;216:key:D;226:key:D;236:key:D;246:key:D;256:key:D;266:key:D;276:key:D;286:key:D;296:key:D' },
    # A dug hole on the map: Digger digs (G), the turn ends, and on day 2 Digger steps west off the hole.
    @{ Name = 'game-dug-hole'; App = 'EternalWars.Game'; Frames = 70; Map = $spellsMap; Seed = 1
       Input = '3:key:Enter;8:press:Digger;12:key:G;17:press:Continue;20:press:End turn;24:key:Enter;44:press:Digger;50:key:Left' },
    # A guild spell set by hand in the editor: select Emberkeep, open the inspector, open a guild slot's picker (the press scrolls the slots into
    # view), then the first level-1 slot's, which closes the other, and pick Brand from its grid (ADR-255).
    @{ Name = 'editor-guild-spell'; App = 'EternalWars.MapEditor'; Frames = 40; Map = $spellsMap
       Input = '5:press:Select;10:click:400,300;20:press:— drawn —;26:click:@— drawn —#1;34:press:Brand' },
    # The siege's gate, keep and towers and Earthquake (ADR-120): the ballista breaks the gate; a second run casts Earthquake.
    @{ Name = 'game-siege-fort'; App = 'EternalWars.Game'; Frames = 62; Map = $fortMap; Seed = 42
       Input = '3:key:Enter;10:key:Up' },
    @{ Name = 'game-siege-citadel'; App = 'EternalWars.Game'; Frames = 62; Map = $citadelMap; Seed = 42
       Settings = '{"interface":{"graphics":"Medium","battleGrid":false,"battleReach":false}}'
       Input = '3:key:Enter;10:key:Up' },
    @{ Name = 'game-siege-low'; App = 'EternalWars.Game'; Frames = 62; Map = $siegeMap; Seed = 42; Resolution = '1280x720'
       Settings = '{"interface":{"graphics":"Low","atmosphere":false}}'
       Input = '3:key:Enter;10:key:Up' },
    @{ Name = 'game-siege-gate'; App = 'EternalWars.Game'; Frames = 104; Map = $siegeMagicMap
       ExpectedLog = 'The Ballista destroys the gate'
       Input = '3:key:Enter;10:key:Up;62:key:D;72:click:972,327' },
    # Aim at the same off-grid footprint. Only a collapse removes the shooter's brass band.
    @{ Name = 'game-siege-keep-damage'; App = 'EternalWars.Game'; Frames = 104; Map = $siegeMagicMap
       GroundCode = 'g'; MasterBallistics = $true; Seed = 42; ExpectedLog = 'The Ballista hits the keep: 1 hit point left.'
       Input = '3:key:Enter;10:key:Up;62:key:D;72:click:1352,327' },
    @{ Name = 'game-siege-keep'; App = 'EternalWars.Game'; Frames = 115; Map = $siegeMagicMap
       GroundCode = 'g'; MasterBallistics = $true; Seed = 1; ExpectedLog = 'The keep falls: Archer'
       Input = '3:key:Enter;10:key:Up;62:key:D;72:click:1352,327' },
    @{ Name = 'game-siege-keep-instant'; App = 'EternalWars.Game'; Frames = 80; Map = $siegeMagicMap
       GroundCode = 'g'; MasterBallistics = $true; Seed = 1; ExpectedLog = 'The keep falls: Archer'
       Settings = '{"speed":{"battle":"Instant"}}'
       Input = '3:key:Enter;10:key:Up;32:key:D;43:click:1352,327' },
    # F9 is available on the adventure map. Finish the first battle before loading the open siege.
    @{ Name = 'game-siege-reload'; App = 'EternalWars.Game'; Frames = 184; Map = $siegeMagicMap; Seed = 42
       ExpectedLog = 'The Ballista destroys the gate'; ExpectedField = '36x24 fort=3'; ReloadGate = $true
       Input = '3:key:Enter;10:key:Up;62:key:D;72:click:972,327;105:key:F5;115:key:Q;135:key:Enter;151:key:F9' },
    @{ Name = 'game-siege-earthquake'; App = 'EternalWars.Game'; Frames = 150; Map = $siegeMagicMap
       Input = '3:key:Enter;10:key:Up;62:key:C;64:press:Earthquake;100:key:D;110:key:D;120:key:D;135:key:D' },
    # The editor's Grail tool, the map settings window's difficulty and hero limit rows (ADR-083, ADR-103) and the town inspector's faction
    # and guild spells (ADR-083, ADR-123).
    @{ Name = 'editor-grail-and-town'; App = 'EternalWars.MapEditor'; Frames = 42; Map = $grailMap
       Input = '3:key:F7;6:click:@General;9:key:Escape;12:press:Grail;16:click:400,450;22:press:Select;26:click:720,560' },
    # The map settings window (F7, ADR-256) on a blank map: every tab; a player added on the Players tab, the arena switch on the General
    # tab, both undone with the window's Undo; F7 closes it on the Bans tab and opens it again there.
    @{ Name = 'editor-map-settings'; App = 'EternalWars.MapEditor'; Frames = 60
       Input = '3:key:F7;6:click:@Players;10:click:@Add player;14:click:@Victory and loss;18:click:@Bans;22:click:@Week events;26:click:@General;30:click:@Arena: a day to prepare, then one battle decides the game;34:click:@Undo;38:click:@Undo;41:click:@Bans;44:key:F7;48:key:F7' },
    # The tournament switch (ADR-366) on a blank map's General tab: the hero limit fixed at 1 and the arena switch hidden; the Victory and loss
    # tab greyed out; closed, Problems lists the two missing start zones; then the template editor's Tournament ticked: the hero limit row goes,
    # and the issues say the start zones are joined through the middle zone.
    @{ Name = 'editor-tournament'; App = 'EternalWars.MapEditor'; Frames = 54
       Input = '3:key:F7;6:click:@General;10:click:@Tournament: two players build up apart, then their heroes fight one battle;14:click:@Victory and loss;18:click:@General;22:key:F7;26:click:@Problems;34:click:@Template;40:click:1141,471' },
    # The map's content (EDIT-12, ADR-257) on a blank map: the map settings window's Rumours tab, a rumour typed and applied; the Players tab
    # with its Factions column ("Any faction"); Escape closes the window. Then a treasure chest placed, selected and named "Hoard" in the
    # inspector's Name field.
    @{ Name = 'editor-map-content'; App = 'EternalWars.MapEditor'; Frames = 100
       Input = '3:key:F7;6:click:@Rumours;10:click:800,330;13:text:They say the old bridge is guarded;50:click:@Apply rumours;54:click:@Players;60:key:Escape;63:click:@Object;66:click:900,450;70:click:@Select;73:click:900,450;79:click:1180,188;82:text:Hoard;90:key:Enter' },
    # The map's texts (EDIT-11, ADR-258) on a blank map: the map settings window's Texts tab; the second player's name edited in place and
    # applied with Enter; the search keeps the rows with "Banner"; the window's Undo takes the name back.
    @{ Name = 'editor-texts'; App = 'EternalWars.MapEditor'; Frames = 44
       Input = '3:key:F7;6:click:@Texts;10:click:930,466;13:text: Banner;20:key:Enter;24:click:800,276;27:text:Banner;36:click:@Undo' },
    # The empty state and the new-map wizard (ADR-259): the editor starts on a blank map with the empty state's card; Ctrl+N opens the wizard:
    # 96 × 96, two levels, snow; Red a computer player; Create map. Then the wizard again with the Duel template: it ends in the Generate tab.
    @{ Name = 'editor-new-map'; App = 'EternalWars.MapEditor'; Frames = 76
       Input = '6:key:Ctrl+N;10:click:@96 × 96;13:click:@The surface and the underground;16:click:@Snow;20:click:@Next;24:click:@Computer#2;28:click:@Next;32:click:@Create map;44:key:Ctrl+N;48:click:@Next;51:click:@Next;55:click:@Duel;59:click:@Go to Generate' },
    # The workspace's regions (EDIT-1, ADR-250) on Ember March: the Monster tool's options wrap in the left region; the right region's
    # splitter dragged to the left; the left region collapsed; F11 hides the others and brings them back; the left region opens again;
    # the Generate tab is brought to the front. Then the menus built from the command registry: Edit (Undo and Redo greyed:
    # nothing to undo), and Tools, where Hero is picked (the palette follows).
    @{ Name = 'editor-shell'; App = 'EternalWars.MapEditor'; Frames = 54; Map = $emberMap
       Input = '4:click:@Monster;8:drag:1036,400,936,400;14:click:@Left panel;19:key:F11;24:key:F11;29:click:@Left panel;33:click:@Generate;37:click:60,22;42:key:Escape;45:click:190,22;48:choose:Hero' },
    # The side bars (ADR-282) on Ember March: Layers on the right bar shows the Layers panel, pressed again it collapses the right region;
    # History at the left bar's foot shows History in the bottom region, pressed again it collapses that; Tools collapses the left region
    # and brings it back; the right region opens on Fairness, and its header's Hide button collapses it; Ctrl+F opens Find on the map
    # and a kind ("dwelling") lists the objects of that kind, named or not.
    @{ Name = 'editor-side-bars'; App = 'EternalWars.MapEditor'; Frames = 60; Map = $emberMap
       Input = '4:click:@Layers;9:click:@Layers;14:click:@History;19:click:@History;24:click:@Tools;29:click:@Tools;34:click:@Fairness;40:click:@Hide#2;45:key:Ctrl+F;49:text:dwelling;56:key:Escape' },
    # The bottom panels and the status bar (EDIT-1, ADR-250) on a blank map: a road, a river and an object are three steps; History lists
    # them and a click on the first jumps back to it (the river and the object are undone and dim); Output keeps the messages (the gate link tool, clicked on empty ground, says what it needs); the status
    # bar's problem counts open Problems, where the warnings are hidden and shown again and the kind Heroes is picked.
    @{ Name = 'editor-bottom-panels'; App = 'EternalWars.MapEditor'; Frames = 66
       Input = '3:click:@Road;6:click:700,600;9:click:@River;12:click:800,500;15:click:@Object;18:click:900,450;21:click:@LinkGates;24:click:1000,300;27:click:@History;31:click:500,736;36:click:@Output;43:click:1327,877;47:click:478,708;51:click:478,708;55:click:604,708;59:choose:Heroes (2)' },
    # The editor's files (EDIT-1, ADR-250) on a blank map: a road makes unsaved work; File > New map, the wizard's Create map asks over it
    # and Cancel stays; Ctrl+N and Create map again, and "Don't save" opens the new map ("Not saved"); File > Save as shows the file dialog in the scenario's own maps folder, and Enter saves the map there ("Saved" with the time).
    @{ Name = 'editor-files'; App = 'EternalWars.MapEditor'; Frames = 60
       Input = '3:click:@Road;6:click:700,600;10:click:24,24;13:choose:New map…;16:click:@Create map;20:click:@Cancel;24:key:Ctrl+N;28:click:@Create map;33:click:@Don''t save;40:click:24,24;43:choose:Save as;49:key:Enter' },
    # Recovery (EDIT-1, ADR-250): a session marker and an autosave (Ember March) are planted, as a crashed editor leaves them; the editor
    # starts on its blank map and offers the autosave; Restore opens it as unsaved work.
    @{ Name = 'editor-recovery'; App = 'EternalWars.MapEditor'; Frames = 30; Recovery = $emberMap
       Input = '12:click:@Restore' },
    # The command palette (EDIT-1, ADR-250) on a blank map: Ctrl+Shift+P, "roa" leaves the Road tool, Enter puts it in use; the
    # palette again, "panel" lists the panel commands with their shortcuts, Down and Enter run the second (the bottom panel collapses).
    @{ Name = 'editor-palette'; App = 'EternalWars.MapEditor'; Frames = 50
       Input = '3:key:Ctrl+Shift+P;10:text:roa;18:key:Enter;24:key:Ctrl+Shift+P;30:text:panel;38:key:Down;42:key:Enter' },
    # Preferences (ADR-250, ADR-705). 150 % is available from 1080p. Reopen to check both saved choices.
    @{ Name = 'editor-preferences'; App = 'EternalWars.MapEditor'; Frames = 50; Resolution = '1920x1080'
       Input = '3:key:Ctrl+Comma;9:click:@High (7.7 GB);13:choose:Medium (5.7 GB);19:click:@100 %;23:choose:150 %;29:click:@OK;38:key:Ctrl+Comma' },
    # The shortcut editor (ADR-275): Preferences' Shortcuts tab, "undo" in the filter; Undo's key gets Ctrl+S, Save's (the conflict in
    # red, OK disabled), then Ctrl+U; OK keeps it; the tab again shows Undo on Ctrl+U.
    @{ Name = 'editor-shortcuts'; App = 'EternalWars.MapEditor'; Frames = 50
       Input = '3:key:Ctrl+Comma;8:click:@Shortcuts;12:text:undo;16:click:@Ctrl+Z;19:key:Ctrl+S;24:click:@Ctrl+S;27:key:Ctrl+U;31:click:@OK;36:key:Ctrl+Comma;40:click:@Shortcuts;44:text:undo' },
    # F1 help (ADR-276): F1 over the Erase tool's button opens the help at the Erase page (made from tools.md); Escape closes it; F1 over
    # the Events tab opens Map events (not the inspector's Events); on the Template tab F1 over the Preview tab opens Preview (random-maps.md).
    @{ Name = 'editor-help'; App = 'EternalWars.MapEditor'; Frames = 60
       Input = '3:click:@Erase;8:key:F1;20:key:Escape;22:click:@Events#2;26:key:F1;34:key:Escape;38:click:@Template;44:click:@Preview;48:key:F1' },
    # The UI's scale and contrast (ADR-277) on Ember March: every panel and window in turn (the left region with the Object tool, the right
    # and bottom tabs, the map settings, Preferences, the wizard, the palette, the help, the Template tab's panels) at 100, 150 and 200 %
    # and in high contrast, which Preferences then turns off in the running editor. Points are the UI's, so the same script runs at every
    # scale.
    @{ Name = 'editor-scale-100'; App = 'EternalWars.MapEditor'; Frames = 100; Map = $emberMap
       Input = '4:click:@Object;8:click:@Layers;11:click:@Overlays;14:click:@Fairness;18:click:@Events;22:click:@Generate;26:click:@History;29:click:@Output;32:click:@Problems;36:key:F7;40:click:@Players;44:click:@Texts;48:key:Escape;51:key:Ctrl+Comma;55:click:@Shortcuts;59:key:Escape;62:key:Ctrl+N;66:key:Escape;69:key:Ctrl+Shift+P;73:key:Escape;76:key:F1;80:key:Escape;83:click:@Template;88:click:@Preview;92:click:@Seeds;96:click:@Graph' },
    @{ Name = 'editor-scale-150'; App = 'EternalWars.MapEditor'; Frames = 100; Map = $emberMap; Preferences = 'ui_scale=150'
       Input = '4:click:@Object;8:click:@Layers;11:click:@Overlays;14:click:@Fairness;18:click:@Events;22:click:@Generate;26:click:@History;29:click:@Output;32:click:@Problems;36:key:F7;40:click:@Players;44:click:@Texts;48:key:Escape;51:key:Ctrl+Comma;55:click:@Shortcuts;59:key:Escape;62:key:Ctrl+N;66:key:Escape;69:key:Ctrl+Shift+P;73:key:Escape;76:key:F1;80:key:Escape;83:click:@Template;88:click:@Preview;92:click:@Seeds;96:click:@Graph' },
    @{ Name = 'editor-scale-200'; App = 'EternalWars.MapEditor'; Frames = 100; Map = $emberMap; Preferences = 'ui_scale=200'
       Input = '4:click:@Object;8:click:@Layers;11:click:@Overlays;14:click:@Fairness;18:click:@Events;22:click:@Generate;26:click:@History;29:click:@Output;32:click:@Problems;36:key:F7;40:click:@Players;44:click:@Texts;48:key:Escape;51:key:Ctrl+Comma;55:click:@Shortcuts;59:key:Escape;62:key:Ctrl+N;66:key:Escape;69:key:Ctrl+Shift+P;73:key:Escape;76:key:F1;80:key:Escape;83:click:@Template;88:click:@Preview;92:click:@Seeds;96:click:@Graph' },
    @{ Name = 'editor-contrast'; App = 'EternalWars.MapEditor'; Frames = 118; Map = $emberMap; Preferences = 'high_contrast=true'
       Input = '4:click:@Object;8:click:@Layers;11:click:@Overlays;14:click:@Fairness;18:click:@Events;22:click:@Generate;26:click:@History;29:click:@Output;32:click:@Problems;36:key:F7;40:click:@Players;44:click:@Texts;48:key:Escape;51:key:Ctrl+Comma;55:click:@Shortcuts;59:key:Escape;62:key:Ctrl+N;66:key:Escape;69:key:Ctrl+Shift+P;73:key:Escape;76:key:F1;80:key:Escape;83:click:@Template;88:click:@Preview;92:click:@Seeds;96:click:@Graph;100:key:Ctrl+Comma;105:click:@High contrast;109:click:@OK' },
    # The card over the blank map the editor starts with (ADR-259): its Sample maps menu opens a shipped map, and the card goes.
    @{ Name = 'editor-empty-state'; App = 'EternalWars.MapEditor'; Frames = 40; Resolution = '1280x720'
       Input = '4:press:Sample maps;10:choose:Harvest Vale;24:expect-no:Start with a template' },
    # Sample maps (ADR-259) from the Help menu: on the Template tab, Help > Sample maps > Two Towns opens it as a new map on the Map tab.
    @{ Name = 'editor-samples'; App = 'EternalWars.MapEditor'; Frames = 40
       Input = '3:click:@Template;8:click:345,22;12:choose:Sample maps;16:choose:Two Towns' },
    # Content picked from pictures, not lists (ADR-281): the Monster tool's creature picker searched for Dwarf (Enter takes the first found) and
    # a Dwarf placed; the Victory and loss tab's artifact picker searched for Iron Band and an Obtain artifact victory added.
    @{ Name = 'editor-content-pickers'; App = 'EternalWars.MapEditor'; Frames = 100
       Input = '4:click:@Monster;8:click:@Timber Wolf (T1);12:text:dwarf;22:key:Enter;26:click:900,450;32:key:F7;36:click:@Victory and loss;40:click:@Victory: capture a town;44:choose:Victory: obtain an artifact;48:click:@Badge of Courage;52:text:iron band;64:key:Enter;68:click:@Add condition;90:key:Escape' },
    # A first map (ADR-279), as a newcomer makes it: the empty state's New map…, the wizard's defaults (two players, blank); Academy from the
    # browser's Towns placed for Blue (the Object tool's Owner) and Dungeon for Red; the two heroes' army warnings fixed from the Problems
    # panel (no problem left); saved as first-map; Test (F5) shows its window and is cancelled.
    @{ Name = 'editor-first-use'; App = 'EternalWars.MapEditor'; Frames = 166
       Input = '6:click:@New map…;14:click:@Next;22:click:@Next;30:click:@Create map;40:click:@Towns;46:click:@Academy;50:click:@Neutral;54:choose:Blue;60:click:600,250;66:click:@Dungeon;70:click:@Blue;74:choose:Red;80:click:1000,600;90:click:700,738;94:click:@Fix;104:click:700,738;108:click:@Fix;118:key:Ctrl+S;124:text:first-map;140:key:Enter;150:key:F5;160:click:@Cancel' },
    # Selection and move (EDIT-1, ADR-250) on a blank map: two chests are placed; the Select tool (V) drags a rectangle over them (the
    # marquee, then tiles and chests selected); a drag from a selected chest moves both (the ghost, then the move); Ctrl+A selects
    # everything, Escape nothing; the Move tool (M) drags one chest onto the other (red ghost, refused); a click selects it, Delete removes it.
    @{ Name = 'editor-selection'; App = 'EternalWars.MapEditor'; Frames = 70
       Input = '3:click:@Object;6:click:700,500;9:click:760,500;12:key:V;15:drag:640,440,820,560;22:drag:700,500,700,400;30:key:Ctrl+A;34:key:Escape;38:key:M;41:drag:730,395,768,395;50:click:730,395;56:key:Delete' }
    # The clipboard, the brushes and the eraser (EDIT-4, ADR-250): a chest and a road drawn with one drag, a rectangle round both, Ctrl+C,
    # Ctrl+V and two clicks (two pasted copies, then the red ghost over the last one), Escape; the Terrain tool (T) with Fill on fills
    # the grass with snow; the eraser (E) dragged over the first chest; undo brings it back.
    @{ Name = 'editor-clipboard'; App = 'EternalWars.MapEditor'; Frames = 84
       Input = '3:click:@Object;6:click:700,500;9:click:@Road;12:drag:650,470,790,470;18:key:V;21:drag:640,440,820,560;27:key:Ctrl+C;30:key:Ctrl+V;33:click:700,300;40:click:1000,500;46:key:Escape;49:key:T;52:click:@Snow;55:click:@Fill;58:click:500,600;66:key:E;69:drag:660,500,740,500;76:click:@Undo' },
    # Resize (EDIT-8, ADR-250) on a blank 36 x 36 map with a chest: the palette opens "Resize map"; the 48 preset grows the map
    # (nothing is lost); the window again, 24 typed as the width: the red hero would be off the map, so the window lists it, and
    # "Remove and resize" makes the map 24 x 48; Undo brings the 48 x 48 map and the hero back.
    @{ Name = 'editor-resize'; App = 'EternalWars.MapEditor'; Frames = 96
       Input = '3:click:@Object;6:click:700,500;10:key:Ctrl+Shift+P;14:text:resize;22:key:Enter;28:click:@48;33:click:@Resize;42:key:Ctrl+Shift+P;46:text:resize;54:key:Enter;60:text:24;66:click:@Resize;74:click:@Remove and resize;86:click:@Undo' },
    # Select, move, stamp and paste (ADR-250): two chests; the Select tool's rectangle takes them and their tiles; a drag moves both;
    # "Save selection as stamp" (the palette) asks for a name and Enter takes "Stamp 1"; Ctrl+C and Ctrl+V paste a copy; the object
    # browser lists the stamp, a click on it puts it on the pointer and a click on the map stamps it; Undo takes the stamp off.
    @{ Name = 'editor-select-move-paste'; App = 'EternalWars.MapEditor'; Frames = 100
       Input = '3:click:@Object;6:click:700,500;9:click:760,500;12:key:V;15:drag:640,440,820,560;22:drag:700,500,700,400;30:key:Ctrl+Shift+P;33:text:stamp;41:key:Enter;48:key:Enter;54:key:Ctrl+C;57:key:Ctrl+V;60:click:950,330;66:key:Escape;70:click:@Object;76:click:@Stamp 1;82:click:560,600;90:click:@Undo' },
    # Inspect the landscape collection, search by site, place a village, undo it and redo it as one step.
    @{ Name = 'editor-landscape-stamps'; App = 'EternalWars.MapEditor'; Frames = 96
       Input = '3:click:@Object;8:click:@Landscape stamps;13:move:156,525;31:click:160,292;33:text:stamp water wheel;42:move:168,359;54:click:@Riverside village;59:move:700,450;63:click:700,450;68:key:Escape;72:key:Escape;77:click:@Undo;85:click:@Redo' },
    # The object browser (EDIT-1, ADR-253): with the Object tool in use, the Mines heading is opened and the gold mine chosen, placed
    # with a click and made a favourite with a right click; then a monster is chosen from its faction and placed; Undo takes it back.
    @{ Name = 'editor-browser-place'; App = 'EternalWars.MapEditor'; Frames = 70
       Input = '3:click:@Object;7:click:@Mines and providers;12:click:@Gold mine;18:click:700,500;24:rclick:@Gold mine;30:click:@Mines and providers;34:click:@Monsters;40:click:@Dwarf;46:click:900,500;54:click:@Undo;62:click:@Redo' },
    # The inspector's sections and jump links (EDIT-1, ADR-254) on a blank map: "portal" is typed into the browser's search, two
    # Portals are placed and linked with the LinkGates tool; the Select tool takes the first and the Inspector shows it with its
    # Identity and Links sections; the jump link selects the partner and shows it; the Links section is closed.
    @{ Name = 'editor-inspector-sections'; App = 'EternalWars.MapEditor'; Frames = 84
       Input = '3:click:@Object;6:click:160,292;8:text:portal;18:click:@Portal;22:click:600,400;26:click:900,520;30:click:@LinkGates;33:click:600,400;36:click:900,520;40:click:@Select;43:click:600,400;56:click:@Leads to Portal #2 at (20,21,L0);66:click:@Links' },
    # Multi-edit and the picture pickers (EDIT-1, ADR-255) on a blank map: two Dwarves are placed from the browser; the Select tool
    # takes the first and the inspector makes it Friendly; a rectangle takes both, the inspector shows "2 × Monster" with "—" for the
    # differing disposition, and Hostile is set on both; the creature picker opens its grid, "timber" narrows it and the Timber Wolf is picked
    # for both; Undo takes the wolves back.
    @{ Name = 'editor-multi-edit'; App = 'EternalWars.MapEditor'; Frames = 110
       Input = '3:click:@Object;6:click:160,292;8:text:dwarf;18:click:@Dwarf;22:click:600,400;26:click:800,400;30:click:@Select;33:click:600,400;42:click:@Aggressive;46:choose:Friendly;52:drag:540,340,880,470;58:click:@—;62:choose:Hostile;70:click:@Dwarf (T1);76:text:timber;84:click:@Timber Wolf (T1);94:click:@Undo' },
    # Scatter and scenery rotation (EDIT-6, ADR-252) on a blank map: the Scatter tool with only walls ticked and a brush of 5 tiles is
    # dragged over the grass (pieces of wall, ways kept open); the Select tool's rectangle takes them; Ctrl+R turns them a quarter
    # turn, Ctrl+M mirrors them; Undo takes the mirroring back.
    @{ Name = 'editor-scatter-rotate'; App = 'EternalWars.MapEditor'; Frames = 70
       Input = '3:click:@Scatter;7:click:@None;11:click:@Wall;14:click:164,308;17:click:164,308;20:click:164,308;23:click:164,308;27:drag:620,470,900,470;36:key:V;40:drag:560,360,960,620;48:key:Ctrl+R;56:key:Ctrl+M;64:click:@Undo' },
    # The editor's camera (ADR-260) on Ember March: Home frames the whole map; Ctrl+1 stores the view; the wheel zooms in and the middle
    # button drags the map; the Select tool's rectangle and F frame the selection; 1 returns to the stored view; the palette's Top-down view
    # looks straight down; Home again.
    @{ Name = 'editor-camera'; App = 'EternalWars.MapEditor'; Frames = 70; Map = $emberMap
       Input = '3:key:Home;8:key:Ctrl+Key1;11:wheel:up,6;15:mdrag:640,400,840,500;20:key:V;23:drag:700,240,950,350;28:key:F;34:key:Key1;40:key:Ctrl+Shift+P;44:text:Top-down;54:key:Enter;62:key:Home' },
    # The Measure tool (U, ADR-283) on Ember March: a click where a hero starts, a click where it goes: the route drawn by day, its steps
    # and days in the status bar.
    @{ Name = 'editor-measure'; App = 'EternalWars.MapEditor'; Frames = 30; Map = $emberMap
       Input = '3:key:U;6:click:540,545;12:click:420,270' },
    # The gates' links (ADR-290): the Link tool (K) draws a cyan arc with a head at each end between two linked two-way monoliths, an orange
    # one from a one-way entrance to its exit, and a post pointing up on the gate whose partner is underground; Escape with nothing
    # selected drops the tool back to Select, and the arrows go.
    @{ Name = 'editor-link-arrows'; App = 'EternalWars.MapEditor'; Frames = 24; Map = $gatesMap
       Input = '3:key:Home;6:key:K;16:key:Escape' },
    # The context menus and the Object tool's options (ADR-286) on Ember March: a right click on the map offers Select all, then (things
    # selected) Deselect; one on a browser entry (found by the search) offers Favourite, then the Object tool; one on a side bar button offers
    # the region's other panels. Then the Object tool's "Snap entrance to a road" and a click that places the chest by the nearest road.
    @{ Name = 'editor-context-menus'; App = 'EternalWars.MapEditor'; Frames = 84; Map = $emberMap
       Input = '3:rclick:540,545;8:choose:Select all;14:rclick:540,545;19:choose:Deselect;24:click:180,451;27:text:chest;36:rclick:@Treasure chest;41:choose:Favourite;46:rclick:@Treasure chest;51:choose:Object;56:rclick:@History;61:choose:Output;66:click:@Snap entrance to a road;72:click:540,545' },
    # On Ember March the two short minimap drags should pan equally within a tile and across its edge.
    # Drag to the red town and hover back without moving the view. Go to (ADR-261) selects Castle, then shows tile 20 10.
    # On a new map, drag underground with the surface ghosted on the minimap and in the map view (ADR-287).
    @{ Name = 'editor-minimap'; App = 'EternalWars.MapEditor'; Frames = 104; Map = $emberMap
       Input = '3:key:Home;5:wheel:up,4,680,370;6:click:1260,720;10:drag:1253,800,1255,800;15:drag:1256,800,1258,800;20:drag:1259,800,1360,740;25:move:1253,800;' +
               '28:key:Ctrl+G;32:text:Castle;40:key:Enter;48:key:Ctrl+G;52:text:20 10;60:key:Enter;68:key:Ctrl+N;72:click:@The surface and the underground;75:click:@Create map;88:key:L;92:click:@Ghost the other level;96:drag:1250,680,1340,775' }
    # The layers (ADR-262) on Ember March: the Layers tab; monsters locked, then Select all takes every thing but them; scenery and the terrain
    # hidden; then all shown and unlocked, and Select all takes the monsters too.
    @{ Name = 'editor-layers'; App = 'EternalWars.MapEditor'; Frames = 60; Map = $emberMap
       Input = '3:key:Home;6:click:@Layers;10:click:@Locked#5;14:key:Ctrl+A;24:click:@Scenery;30:click:@Terrain#2;40:click:@Show and unlock all;50:key:Ctrl+A' }
    # The overlays (ADR-264) on Ember March, one after another with their legend over the map: passability, owners, guard strength, reach
    # from the first start, height contours, the start zones (not a generated map). Then a map generated in the Generate tab, and its zones
    # laid out again from its description.
    @{ Name = 'editor-overlays'; App = 'EternalWars.MapEditor'; Frames = 450; Map = $emberMap
       Input = '3:key:Home;6:click:@Overlays;10:click:@Passability;18:click:@Owners;26:click:@Guard strength;34:click:@Reach;42:click:@Height contours;50:click:@Zones;58:click:@Generate;62:click:@Generate;64:wait:Generating the map;80:click:@Overlays;84:click:@Zones' }
    # The Fairness tab (EDIT-9, ADR-266) on Ember March: each start's numbers and the warnings. File > Export report writes the Markdown
    # beside the map (Enter in the file dialog), File > Export map picture the level shown top-down as a PNG.
    @{ Name = 'editor-fairness'; App = 'EternalWars.MapEditor'; Frames = 80; Map = $emberMap; Clean = @('ember report.md', 'ember.png')
       Input = '3:key:Home;6:click:@Fairness;16:click:24,24;20:choose:Export report (Markdown)…;30:key:Enter;44:click:24,24;48:choose:Export map picture (PNG)…;58:key:Enter' }
    # Test (EDIT-5, ADR-267) on Ember March: F5 opens the Test window; player 2, the others off, the map revealed and the cheats change the
    # command it shows, seen in the frames (PlayTestTests checks the arguments themselves). Cancel closes it: nothing is started.
    @{ Name = 'editor-playtest-args'; App = 'EternalWars.MapEditor'; Frames = 40; Map = $emberMap
       Input = '3:key:F5;8:click:@2 Red;12:click:@The other players do nothing (off);16:click:@Reveal the map;20:click:@Cheat panel (resources, levels, creatures);32:click:@Cancel' }
    # A play-test as the editor's Test starts it (ADR-267): Ember March at once as player 1 on day 8, the others off, the map revealed, the
    # cheat panel; Resources gives the resources.
    @{ Name = 'game-playtest'; App = 'EternalWars.Game'; Frames = 40; Map = $emberMap; Args = @('--player=1', '--others=off', '--reveal', '--day=8', '--cheats')
       Input = '20:click:@Resources' }
)

# The adventure map's budget with the new HUD (ADR-308, ADR-309): Ember March at 2560x1440 with the overlay from the start (its numbers in the
# log every ten frames); Tab selects a hero (the bottom row filled), the pointer crosses the map (the status bar follows), the camera pans over it.
$scenarios += @{ Name = 'game-map-budget'; App = 'EternalWars.Game'; Frames = 90; Map = $emberMap; Resolution = '2560x1440'; Args = @('--budget=2560x1440')
    Input = '3:key:Enter;12:key:Tab;20:move:1100,600;30:move:1400,800;40:hold:D,15;60:hold:S,15;80:key:F3' }

# The battle HUD's narrow form (ADR-314): at 1280x720 the stack panel keeps Attack, Defense and health, the log a line shorter; the
# pointer over the field puts what a click would do on the status bar.
$scenarios += @{ Name = 'game-battle-narrow'; App = 'EternalWars.Game'; Frames = 50; Map = $battleMap; Resolution = '1280x720'
    Input = '3:key:Enter;10:key:Right;34:move:640,330;42:move:450,330' }

# The adventure HUD's screenshot set (ADR-309): the towns map at each window size (21:9 as 2560x1080: a window must fit on the desktop to be recorded whole) and UI scale, as set and mirrored, with
# Orrin selected (his card and army in the bottom row). Each starts from a settings file with the scale
# and the mirror already chosen.
foreach ($size in '1280x720', '1280x800', '1920x1080', '2560x1440', '2560x1080') {
    foreach ($scale in 100, 150, 200) {
        foreach ($mirrored in $false, $true) {
            $scenarios += @{ Name = "hud-$size-$scale$(if ($mirrored) { '-mirrored' })"; App = 'EternalWars.Game'; Frames = 24; Map = $townsMap
                Resolution = $size; Settings = "{ `"interface`": { `"uiScalePercent`": $scale }, `"layout`": { `"mirrored`": $($mirrored.ToString().ToLower()) } }"
                Input = '3:key:Enter;10:key:Tab' }
        }
    }
}

# The hero and exchange screens' screenshot set (ADR-407 step 5): each at 1280x720 and 1920x1080 at 100 %, and at 1920x1080 and 2560x1440 at
# the largest UI scale (200 %), as set and mirrored (the hero screen's columns swap sides; the page scrolls where it does not fit, ADR-460). The
# hero screen on Elodie Marsh with the Cape of Conjuring picked (its slot ringed, the page scrolled to it on a small window); the
# exchange of Orrin and Valeska with his blade picked (its hover badge; the army is at the page's foot, below the fold at 200 %).
foreach ($view in '1280x720-100', '1920x1080-100', '1920x1080-200', '2560x1440-200') {
    $size, $scale = $view -split '-'
    foreach ($mirrored in $false, $true) {
        $settings = "{ `"interface`": { `"uiScalePercent`": $scale }, `"layout`": { `"mirrored`": $($mirrored.ToString().ToLower()) } }"
        $suffix = "$view$(if ($mirrored) { '-mirrored' })"
        $scenarios += @{ Name = "hero-screen-$suffix"; App = 'EternalWars.Game'; Frames = 24; Map = $heroScreenMap
            Seed = 405099357; Resolution = $size; Settings = $settings; Input = '3:key:Enter;10:key:H;16:press:Cape of Conjuring' }
        $scenarios += @{ Name = "exchange-screen-$suffix"; App = 'EternalWars.Game'; Frames = 24; Map = $exchangeMap
            Resolution = $size; Settings = $settings; Input = '3:key:Enter;10:key:Right;16:click:@Rusted Blade' }
    }
}

# The HUD's panels at 60 % opacity (ADR-310): the map shows through their fill, the rims stay whole.
$scenarios += @{ Name = 'hud-1920x1080-100-opacity-60'; App = 'EternalWars.Game'; Frames = 24; Map = $townsMap; Resolution = '1920x1080'
    Settings = '{ "interface": { "panelOpacityPercent": 60 } }'; Input = '3:key:Enter;10:key:Tab' }

# The battle HUD's screenshot set (ADR-314), as the adventure HUD's: the battle with the imps at each window size and UI scale, the
# timeline at the bottom and on top (the Layout tab's initiative bar). Each starts from a settings file with the scale and the edge chosen.
foreach ($size in '1280x720', '1280x800', '1920x1080', '2560x1440', '2560x1080') {
    foreach ($scale in 100, 150, 200) {
        foreach ($edge in 'Bottom', 'Top') {
            $scenarios += @{ Name = "battle-hud-$size-$scale-$($edge.ToLower())"; App = 'EternalWars.Game'; Frames = 40; Map = $battleMap
                Resolution = $size; Settings = "{ `"interface`": { `"uiScalePercent`": $scale }, `"layout`": { `"initiativeBar`": `"$edge`" } }"
                Input = '3:key:Enter;10:key:Right' }
        }
    }
}

# The battle scene's budget (ADR-308) in a full battle: the siege at 2560x1440 with the overlay from the start (its numbers in the log every
# ten frames): walls, towers, moat, both armies and the HUD; the footman defends, the ballista shoots the wall, quick combat.
$scenarios += @{ Name = 'game-battle-budget'; App = 'EternalWars.Game'; Frames = 150; Map = $siegeMap; Resolution = '2560x1440'; Args = @('--budget=2560x1440')
       ExpectedLog = 'The Ballista hits the wall section'
    Input = '3:key:Enter;10:key:Up;62:key:D;72:click:1568,343;90:key:D;100:key:D;125:key:Q;140:key:Enter' }

# Compare the same approach and formation on each walkable ground. Use the existing battle and siege
# fixtures so changes to their rosters, camera and controls exercise the new looks too (ADR-737).
$grounds = [ordered]@{
    grass = 'g'; dirt = 'd'; rough = 'r'; highlands = 'h'; forest = 'f'; wasteland = 'x'
    snow = 'n'; lava = 'l'; subterranean = 'u'; sand = 's'; swamp = 'w'; beach = 'b'
    ice = 'i'; shallows = '='; cursed = 'c'; rocky = 'k'; tundra = 't'; circles = 'o'; coal = 'm'
}
foreach ($ground in $grounds.Keys) {
    $scenarios += @{ Name = "game-field-$ground"; App = 'EternalWars.Game'; Frames = 38; Map = $battleMap
        GroundCode = $grounds[$ground]; Seed = 42; Input = '3:key:Enter;10:key:Right;30:key:W'
        ExpectedLog = 'Orrin against Neutral Imp' }
}
# Move the Footman into open reach. Inspect the landing and the cleared surface a second later.
foreach ($ground in 'shallows','snow','forest') {
    $scenarios += @{ Name = "game-footfall-$ground"; App = 'EternalWars.Game'; Frames = 54; Map = $battleMap
        GroundCode = $grounds[$ground]; Seed = 42; Input = '3:key:Enter;10:key:Right;26:click:575,315;45:expect:Archer to act'
        ExpectedLog = 'Orrin against Neutral Imp' }
}
$townGrounds = [ordered]@{
    haven = 'grass'; sylvan = 'forest'; academy = 'snow'; necropolis = 'cursed'; inferno = 'lava'
    dungeon = 'subterranean'; stronghold = 'rough'; 'swamp-bestiary' = 'swamp'
}
foreach ($townId in $townGrounds.Keys) {
    $shotSeed = if ($townId -in 'stronghold','swamp-bestiary') { 1 } else { 42 }
    $scenarios += @{ Name = "game-fortress-$townId"; App = 'EternalWars.Game'; Frames = 104; Map = $siegeMagicMap
        GroundCode = $grounds[$townGrounds[$townId]]; TownStyle = $townId; Seed = $shotSeed
        Input = '3:key:Enter;10:key:Up;62:key:D;72:click:972,327'; ExpectedLog = 'The Ballista destroys the gate' }
}
$scenarios += @{ Name = 'game-battle-inferno-budget'; App = 'EternalWars.Game'; Frames = 104; Map = $siegeMagicMap
    GroundCode = $grounds.lava; TownStyle = 'inferno'; Seed = 42; Resolution = '2560x1440'; Args = @('--budget=2560x1440')
    Input = '3:key:Enter;10:key:Up;62:key:D;72:click:1600,592'; ExpectedLog = 'The Ballista destroys the gate' }
$scenarios += @{ Name = 'game-battle-marsh-low'; App = 'EternalWars.Game'; Frames = 62; Map = $siegeMagicMap
    GroundCode = $grounds.swamp; TownStyle = 'swamp-bestiary'; Seed = 1; Resolution = '1280x720'
    Settings = '{"interface":{"graphics":"Low","atmosphere":false}}'
    Input = '3:key:Enter;10:key:Up' }
$scenarios += @{ Name = 'game-battle-ice-medium'; App = 'EternalWars.Game'; Frames = 62; Map = $siegeMagicMap
    GroundCode = $grounds.ice; TownStyle = 'dungeon'; Seed = 42
    Settings = '{"interface":{"graphics":"Medium","battleGrid":false,"battleReach":false}}'
    Input = '3:key:Enter;10:key:Up' }

# The saved breach keeps the defending town's street even on foreign ground.
$iceGate = ($scenarios | Where-Object Name -eq 'game-siege-reload').Clone()
$iceGate.Name = 'game-siege-dungeon-reload'
$iceGate.GroundCode = $grounds.ice
$iceGate.TownStyle = 'dungeon'
$scenarios += $iceGate

# Damage removes the dome and its ribs together, preserving the protected shooter.
$dome = ($scenarios | Where-Object Name -eq 'game-siege-keep-damage').Clone()
$dome.Name = 'game-siege-academy-damage'
$dome.GroundCode = $grounds.snow
$dome.TownStyle = 'academy'
$scenarios += $dome

# Match the offensive machines on the same approach, with both support slots occupied.
$engineHeroes = [ordered]@{ cannon = 'academy.aurelian'; catapult = 'stronghold.mazga'; glaive = 'sylvan.faelar' }
$engineResults = @{ cannon = 'The Cannon destroys'; catapult = 'The Catapult destroys'; glaive = 'The Glaivethrower misses' }
foreach ($engine in $engineHeroes.Keys) {
    $orders = if ($engine -eq 'glaive') { '62:click:972,327' } else { '62:key:D;72:key:D;82:key:D;109:click:972,327' }
    $scenarios += @{ Name = "game-engine-$engine"; App = 'EternalWars.Game'; Frames = 132; Map = $siegeMagicMap
        GroundCode = 'g'; Driver = $engineHeroes[$engine]; Seed = 42
        Input = "3:key:Enter;10:key:Up;$orders"; ExpectedLog = "$($engineResults[$engine]) the gate." }
}
$scenarios += @{ Name = 'game-actor-flight'; App = 'EternalWars.Game'; Frames = 62; Map = $battleMap
    GroundCode = 'g'; Flyers = $true; Seed = 42
    Input = '3:key:Enter;10:key:Right;26:click:881,346;44:click:860,445'; ExpectedLog = 'Bone Dragon strikes back' }
$scenarios += @{ Name = 'game-actor-rebirth'; App = 'EternalWars.Game'; Frames = 64; Map = $battleMap
    GroundCode = 'g'; Phoenix = $true; Seed = 42
    Input = '3:key:Enter;10:key:Right'; ExpectedLog = 'rise from the ashes' }
# A Phoenix flies across the board first. Compare the same contact and counterattack
# at 20 fps, one representative per family. The original rebirth case covers infantry.
foreach ($counter in 'haven.champion','sylvan.pegasus','academy.iron-golem','necropolis.bone-dragon',
        'inferno.pit-fiend','dungeon.manticore','stronghold.roc','swamp-bestiary.hydra',
        'conflux.fire-elemental','dragon-utopia.green-dragon','neutral.wolf',
        'necropolis.death-knight','swamp-bestiary.chaos-hydra','haven.griffin','haven.royal-griffin',
        'sylvan.fire-bird','sylvan.silver-pegasus','stronghold.thunderbird',
        'haven.footman','haven.guardian','haven.inquisitor','academy.animated-armor','inferno.pit-lord','sylvan.hunter',
        'haven.sacred-warrior',
        'inferno.cerberus','stronghold.wolf-raider','dungeon.scorpicore','sylvan.unicorn','inferno.nightmare',
        'swamp-bestiary.mighty-gorgon','neutral.mammoth') {
    $scenarios += @{ Name = "game-actor-counter-$($counter.Split('.')[1])"; App = 'EternalWars.Game'
        Frames = 76; Fps = 20; Map = $battleMap; GroundCode = 'g'; Phoenix = $true; Counter = $counter; Seed = 42
        Input = '3:key:Enter;10:key:Right'; ExpectedLog = 'strikes back at Phoenix' }
}
# The faster beast waits. Defend with the Golem so the beast crosses the field before round two.
foreach ($beast in 'dungeon.manticore','stronghold.wolf-raider','inferno.cerberus','sylvan.unicorn') {
    $scenarios += @{ Name = "game-actor-pursuit-$($beast.Split('.')[1])"; App = 'EternalWars.Game'
        Frames = 58; Fps = 30; Map = $battleMap; GroundCode = 'g'; Pursuit = $beast; Seed = 42
        Input = '3:key:Enter;10:key:Right;22:key:D'; ExpectedLog = 'Round 2.' }
}
# The Seraph can reach the Golem on its first turn, before the Golem can defend.
$scenarios += @{ Name = 'game-actor-pursuit-seraph'; App = 'EternalWars.Game'; Frames = 58; Fps = 30
    Map = $battleMap; GroundCode = 'g'; Pursuit = 'haven.seraph'; Seed = 42
    Input = '3:key:Enter;10:key:Right'; ExpectedLog = 'Seraph attacks Iron Golem' }
$scenarios += @{ Name = 'game-actor-return-fire'; App = 'EternalWars.Game'; Frames = 58; Map = $battleMap
    GroundCode = 'g'; ReturnFire = $true; Seed = 42
    Input = '3:key:Enter;10:key:Right'; ExpectedLog = 'Monk shoots back at Hunter' }

$scenarios += @{ Name = 'game-actor-crossbow'; App = 'EternalWars.Game'; Frames = 68; Fps = 30; Map = $battleMap
    GroundCode = 'g'; Seed = 42; Input = '3:key:Enter;10:key:Right'; ExpectedLog = 'Marksman shoots Iron Golem' }

# The same occupied square must receive rubble at every speed, including skipped playback.
$meteor = $scenarios | Where-Object Name -eq 'game-meteor-rubble'
foreach ($speed in 'Fast','Instant') {
    $variant = $meteor.Clone()
    $variant.Name = "game-meteor-rubble-$($speed.ToLowerInvariant())"
    $variant.Settings = @{ speed = @{ battle = $speed } } | ConvertTo-Json -Compress
    $scenarios += $variant
}

$battleSpells = @(
    @('chaos.fire-wall','inferno','Fire Wall'), @('nature.thornwall','sylvan','Thornwall'),
    @('death.bone-wall','necropolis','Bone Wall'), @('light.consecrate','haven','Consecrate'),
    @('nature.summon-pack','sylvan','Call the Herd'), @('nature.call-lightning','sylvan','Call Lightning','1270,309'),
    @('light.resurrection','haven','Resurrection','355,309')
)
foreach ($spell in $battleSpells) {
    $target = if ($spell.Count -gt 3) { $spell[3] } else { '674,402' }
    $scenarios += @{ Name = "game-cast-$($spell[0].Split('.')[1])"; App = 'EternalWars.Game'; Frames = 92
        Map = $siegeMagicMap; GroundCode = 'g'; CastSpell = $spell[0]; School = $spell[1]; Seed = 42
        Input = "3:key:Enter;10:key:Up;62:key:C;66:press:$($spell[2]);73:click:$target"
        ExpectedLog = "Orrin casts $($spell[2])" }
}

# Hold at deployment so the AI cannot move or kill a stack before its silhouette is checked.
# Two seven-slot armies per page. Leave both sides occupied on the last page.
$roster = @(Import-Csv (Join-Path $root 'src/Core/data/creatures.csv') | ForEach-Object id)
if (!$roster.Count -or ($roster | Sort-Object -Unique).Count -ne $roster.Count) { throw 'Expected a unique creature roster.' }
# The editor sees every ID. In play keep all four ranks within the starting hero's sight.
$scenarios += @{ Name = 'editor-adventure-guards'; App = 'EternalWars.MapEditor'; Frames = 44
    Map = $battleMap; GuardIds = $roster; GuardColumns = 21; GroundCode = 'g'; Seed = 42
    Input = '8:wheel:down,9,700,400;29:wheel:up,7,700,400' }
$guards = @('haven.footman','haven.crusader','sylvan.pegasus','sylvan.silver-pegasus',
    'academy.titan','dragon-utopia.green-dragon','neutral.mammoth','dungeon.stalker',
    'stronghold.wolf-raider','swamp-bestiary.chaos-hydra','inferno.succubus','conflux.wisp',
    'haven.archer','necropolis.bone-dragon','sylvan.phoenix','haven.archer')
foreach ($preset in 'High','Low') {
    $scenarios += @{ Name = "game-adventure-guards-$($preset.ToLower())"; App = 'EternalWars.Game'; Frames = 80
        Map = $battleMap; GuardIds = $guards; GuardColumns = 4; GroundCode = 'g'; Seed = 42
        Settings = "{ `"interface`": { `"graphics`": `"$preset`", `"atmosphere`": false } }"
        Input = '3:key:Enter;29:wheel:up,5,800,400;46:hold:Q,6,camera;55:hold:E,12,camera;70:wheel:down,8,800,400' }
}
for ($first = 0; $first -lt $roster.Count; $first += 14) {
    $page = $first / 14 + 1
    $actors = @($roster[$first..([Math]::Min($first + 13, $roster.Count - 1))])
    if ($actors.Count -eq 1) { $actors += $roster[0] }
    foreach ($preset in 'High','Low') {
        $textures = if ($preset -eq 'High') { 1024 } else { 256 }
        $scenarios += @{ Name = 'game-roster-{0}-{1:D2}' -f $preset.ToLower(),[int]$page
            App = 'EternalWars.Game'; Frames = 26; Map = $siegeMagicMap; GroundCode = 'g'; Seed = 42
            Roster = $actors; NoFort = $true; Settings = "{ `"interface`": { `"graphics`": `"$preset`" } }"
            Input = '3:key:Enter;10:key:Up'; ExpectedField = "30x24 fort=0 textures=$textures"
            ExpectedLog = 'Orrin against Stonewatch garrison.' }
    }
}
# Check the pale Academy casters and bright spirits on terrain with similar colours.
foreach ($surface in 'snow','ice','lava') {
    $actor = if ($surface -eq 'snow') { 'academy.snow-maiden' } else { 'conflux.fire-elemental' }
    $page = $scenarios | Where-Object { $_.Name -like 'game-roster-high-*' -and $_.Roster -contains $actor }
    $contrast = $page.Clone()
    $contrast.Name = "game-roster-contrast-$surface"
    $contrast.GroundCode = $grounds[$surface]
    $scenarios += $contrast
}
foreach ($columns in 28,34) {
    $scenarios += @{ Name = "game-deploy-$columns"; App = 'EternalWars.Game'; Frames = 56
        Map = $necromancyMap; GroundCode = 'g'; Columns = $columns; Seed = 42
        Input = "3:key:Enter;10:key:Right;40:press:$columns"; ExpectedField = "${columns}x24 fort=0" }
}
$scenarios += @{ Name = 'game-deploy-leave'; App = 'EternalWars.Game'; Frames = 30
    Map = $necromancyMap; GroundCode = 'g'; Columns = 34; Seed = 42
    Input = '3:key:Enter;10:key:Right'; ExpectedLog = 'Battle width choice: collected' }
$scenarios += @{ Name = 'game-bank-churchyard'; App = 'EternalWars.Game'; Frames = 40
    Map = $siegeMagicMap; GroundCode = 'g'; Bank = $true; Seed = 42
    Input = '3:key:Enter;10:key:Up'; ExpectedLog = 'against Churchyard guard.'; ExpectedField = '30x24 fort=0' }
. "$PSScriptRoot/smoke/battle-roster.ps1"
$scenarios += @{ Name = 'game-siege-threshold'; App = 'EternalWars.Game'; Frames = 166
    Map = $siegeMagicMap; GroundCode = 'g'; Seed = 1; Roster = @('necropolis.bone-dragon','haven.pikeman')
    CastSpell = 'arcana.teleport'; School = 'academy'; ExpectedField = '36x24 fort=3'
    Input = '3:key:Enter;10:key:Up;26:key:Enter;84:key:C;88:press:Teleport;95:click:345,325;101:click:1074,320;127:click:911,326'
    ExpectedLog = 'Teleport takes Bone Dragon across the field' }
$scenarios += @{ Name = 'game-siege-crowded'; App = 'EternalWars.Game'; Frames = 66
    Map = $siegeMagicMap; GroundCode = 'g'; Seed = 42; Resolution = '2560x1440'; Args = @('--budget=2560x1440')
    Roster = $crowdedRoster
    Input = '3:key:Enter;10:key:Up'; ExpectedField = '36x24 fort=3'; ExpectedLog = 'against Stonewatch garrison.' }
$scenarios += @{ Name = 'game-siege-reinforcements'; App = 'EternalWars.Game'; Frames = 120
    Map = $siegeMagicMap; GroundCode = 'g'; Seed = 42; Roster = $crowdedRoster
    CastSpell = 'nature.summon-pack'; School = 'sylvan'; ExpectedField = '36x24 fort=3'
    Input = '3:key:Enter;10:key:Up;26:key:Enter;84:key:C;88:press:Call the Herd;95:click:674,402'
    ExpectedLog = 'Call the Herd calls' }
$scenarios += @{ Name = 'game-siege-walls'; App = 'EternalWars.Game'; Frames = 165
    Map = $siegeMagicMap; GroundCode = 'g'; Seed = 42; Roster = $crowdedRoster
    CastSpell = 'chaos.fire-wall'; School = 'inferno'; ExpectedField = '36x24 fort=3'
    Settings = '{"speed":{"battle":"Instant"}}'
    Input = '3:key:Enter;10:key:Up;26:key:Enter;34:key:C;38:press:Fire Wall;44:click:674,402;50:key:D;55:key:D;60:key:D;65:key:D;70:key:D;75:key:D;80:key:D;85:key:D;100:key:C;105:press:Fire Wall;112:click:725,402'
    ExpectedLog = 'Battle zones: 2 after chaos.fire-wall' }

# Every scenario has a seed of its own, so its games and battles are the same on every run (ADR-239): the entry's Seed, else one made from
# its name (32-bit FNV-1a); -Seed overrides both. Scenarios without a new game (the main menu, a replay, the editor) pass it unused.
foreach ($scenario in $scenarios) {
    if ($scenario.App -eq 'EternalWars.Game' -and -not $scenario.ContainsKey('Resolution')) {
        $scenario.Resolution = '1600x900'
    }
    if ($null -ne $Seed) { $scenario.Seed = $Seed }
    elseif (-not $scenario.ContainsKey('Seed')) {
        [uint32]$hash = 2166136261
        foreach ($byte in [Text.Encoding]::UTF8.GetBytes($scenario.Name)) { $hash = [uint32](([uint64]($hash -bxor $byte) * 16777619) % 4294967296) }
        $scenario.Seed = $hash
    }
}
$patterns = @($Only -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$selected = @($scenarios | Where-Object { $name = $_.Name; @($patterns | Where-Object { $name -like $_ }).Count -gt 0 } | Sort-Object { -$_.Frames }) # the longest first, so they do not end the run alone
if ($List) { return $selected }
foreach ($scenario in $selected) {
    if (!$scenario.GroundCode) { continue }
    $fixture = Get-Content -Raw -LiteralPath $scenario.Map | ConvertFrom-Json -AsHashtable
    if ($scenario.GuardIds) {
        $columns = $scenario.GuardColumns
        $fixture.width = 2 * $columns + 5
        $fixture.height = 2 * [int][Math]::Ceiling($scenario.GuardIds.Count / $columns) + 3
        $fixture.terrain[0] = @('') * $fixture.height
        $fixture.heroes[0].x = $columns + 2 - ($columns % 2)
        $fixture.heroes[0].y = [int][Math]::Floor($fixture.height / 2)
        $fixture.heroes[1].x = $fixture.width - 1
        $fixture.heroes[1].y = $fixture.height - 1
        $fixture.objects = @(for ($i = 0; $i -lt $scenario.GuardIds.Count; $i++) {
            @{ kind = 'monster'; definition = 'monster'; id = $i + 1; creature = $scenario.GuardIds[$i]
               count = 9; disposition = 'Savage'; neverFlees = $true
               x = 3 + 2 * ($i % $columns); y = 2 + 2 * [int][Math]::Floor($i / $columns) }
        })
    }
    for ($row = 0; $row -lt $fixture.height; $row++) {
        $fixture.terrain[0][$row] = $scenario.GroundCode * $fixture.width
    }
    if ($scenario.TownStyle) {
        $fortress = $fixture.objects | Where-Object { $_.definition -eq 'town.haven' }
        $fortress.definition = "town.$($scenario.TownStyle)"
    }
    if ($scenario.Driver) {
        $fixture.heroes[0].type = $scenario.Driver
        $fixture.heroes[0].warMachines = @('Offensive','Tent','Cart')
    }
    if ($scenario.MasterBallistics) { $fixture.heroes[0].skills['machines.ballistics'] = 'Master' }
    if ($scenario.Flyers) {
        $fixture.heroes[0].army[0].creature = 'haven.griffin'
        $fixture.heroes[0].army[1].creature = 'necropolis.bone-dragon'
    }
    if ($scenario.Phoenix) {
        $fixture.heroes[0].army = @($fixture.heroes[0].army[0])
        if ($scenario.Counter) { $fixture.heroes[0].army[0].creature = $scenario.Counter }
        $fixture.heroes[0].army[0].count = 1200
        $fixture.objects[0].creature = 'sylvan.phoenix'
        $fixture.objects[0].count = 1
    }
    if ($scenario.Pursuit -or $scenario.Name -eq 'game-actor-crossbow') {
        $fixture.heroes[0].army = @($fixture.heroes[0].army[0])
        $fixture.heroes[0].army[0].creature = 'academy.iron-golem'
        $fixture.objects[0].creature = $scenario.Pursuit ?? 'haven.marksman'
        if ($scenario.Pursuit) { $fixture.objects[0].count = 1 }
    }
    if ($scenario.ReturnFire) {
        $fixture.heroes[0].army = @($fixture.heroes[0].army[0])
        $fixture.heroes[0].army[0].creature = 'haven.monk'
        $fixture.objects[0].creature = 'sylvan.hunter'
    }
    if ($scenario.CastSpell) {
        $fixture.heroes[0].spells = @($scenario.CastSpell)
        $fixture.heroes[0].skills["magic.$($scenario.School).spells"] = 'Master'
    }
    if ($scenario.Name -eq 'game-siege-threshold') {
        # A worn scroll uses Mastery, giving the dragon the whole field as a landing choice.
        $fixture.heroes[0].skills['magic.academy.mastery'] = 'Basic'
        $fixture.heroes[0].artifacts = @('spell-scroll-2:arcana.teleport')
    }
    if ($scenario.Columns) { $fixture.heroes[0].skills['tactics.tactics'] = 'Expert' }
    if ($scenario.Bank) {
        # Churchyard entrance (8,8), immediately north of Orrin.
        $fixture.objects = @(@{ kind = 'bank'; definition = 'bank.churchyard'; id = 1; x = 7; y = 7 })
        $fixture.heroes[0].skills['tactics.tactics'] = 'Expert'
    }
    if ($scenario.Roster) {
        Set-BattleRoster $fixture $scenario.Roster
        $fixture.heroes[0].skills['tactics.tactics'] = 'Basic'
        if ($scenario.NoFort) { $null = $fixture.objects[0].buildings.Remove('fort') }
        else { $fixture.heroes[0].warMachines = @('Offensive','Tent','Cart') }
    }
    $scenario.Map = Join-Path $Out "$($scenario.Name).ewmap.json"
    $fixture | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath $scenario.Map
}
foreach ($pattern in $patterns) {
    if (!($selected.Name -like $pattern)) { throw "No scenario matches $pattern." }
}
$watch = [Diagnostics.Stopwatch]::StartNew()
$run = {
    $scenario = $_
    $started = [Diagnostics.Stopwatch]::StartNew()
    $dir = Join-Path $using:Out $scenario.Name
    New-Item -ItemType Directory -Force $dir | Out-Null
    # No frames of an earlier, longer run stay behind.
    Remove-Item (Join-Path $dir 'frame*') -ErrorAction SilentlyContinue
    # Every game scenario starts from the default settings (ADR-090), whatever this computer's settings file says, and keeps its
    # autosaves to itself: scenarios run side by side, and this computer's saves stay as they are.
    $settings = Join-Path $dir 'settings.json'
    Remove-Item $settings -ErrorAction SilentlyContinue
    # The editor keeps its workspace layout beside the settings file: every scenario starts from the default layout.
    Remove-Item (Join-Path $dir 'editor-settings.cfg') -ErrorAction SilentlyContinue
    # ... unless the scenario starts with preferences of its own (the UI's scale, the contrast: ADR-277).
    if ($scenario.Preferences) { Set-Content (Join-Path $dir 'editor-settings.cfg') "[preferences]`n$($scenario.Preferences)" }
    # ... or the game's settings of its own (the UI scale, the mirror).
    if ($scenario.Settings) { Set-Content $settings $scenario.Settings }
    # ... and its maps folder and its autosaves with the session marker, which a run ended by --quit-after leaves behind.
    Remove-Item (Join-Path $dir 'maps'), (Join-Path $dir 'autosave'), (Join-Path $dir 'stamps'), (Join-Path $dir 'cache'), (Join-Path $dir 'templates'), (Join-Path $dir 'template-autosave') -Recurse -ErrorAction SilentlyContinue
    # ... and the files it writes beside its map (exports), so no save dialog asks to overwrite them.
    foreach ($file in @($scenario.Clean)) { if ($file) { Remove-Item (Join-Path $using:Out $file) -ErrorAction SilentlyContinue } }
    if ($scenario.Recovery) {
        $autosave = Join-Path $dir 'autosave'
        New-Item -ItemType Directory -Force $autosave | Out-Null
        Set-Content (Join-Path $autosave 'session.marker') 'planted'
        Copy-Item $scenario.Recovery (Join-Path $autosave 'autosave-20261120-101500.ewmap.json')
    }
    $saves = Join-Path $dir 'saves'
    Remove-Item $saves -Recurse -ErrorAction SilentlyContinue
    if ($scenario.SeedSaveReplay) {
        New-Item -ItemType Directory -Force $saves | Out-Null
        Copy-Item -LiteralPath $scenario.SeedSaveReplay -Destination (Join-Path $saves 'smoke.ewsave.json')
    }
    $userArgs = @("--autoinput=$($scenario.Input)", "--settings=$settings", "--saves=$saves")
    if ($scenario.Map) { $userArgs += "--map=$($scenario.Map)" }
    $userArgs += "--seed=$($scenario.Seed)"
    if ($scenario.Replay) { $userArgs += "--replay=$($scenario.Replay)" }
    if ($scenario.Args) { $userArgs += $scenario.Args } # further launch arguments (a play-test's, ADR-267)
    # The game opens on the main menu; the scenarios start on the new-game screen unless they test the menu.
    if ($scenario.App -eq 'EternalWars.Game' -and -not $scenario.MainMenu -and -not $scenario.Scene) { $userArgs += '--new-game' }
    $fps = if ($scenario.Fps) { $scenario.Fps } else { 10 }

    # --settings and --saves isolate the game, but Godot also writes its own log and Vulkan pipeline cache under user://.
    # Give each child a private data root without changing the environment of the other runspaces or the desktop.
    $data = Join-Path $dir 'engine-data'
    New-Item -ItemType Directory -Force $data | Out-Null
    if ($scenario.SeedSaveReplay -and ($IsWindows -or $IsLinux)) {
        $appData = $IsWindows ? 'Godot/app_userdata' : 'godot/app_userdata'
        $replays = Join-Path $data "$appData/Eternal Wars/replays"
        New-Item -ItemType Directory -Force $replays | Out-Null
        Copy-Item -LiteralPath $scenario.SeedSaveReplay -Destination (Join-Path $replays 'smoke.ewreplay.json')
    }
    $movie = Join-Path $dir ($using:Png ? 'frame.png' : 'frame.avi')
    # With many Godot processes starting at once, one now and then dies at start without a word (seen about once in 400 starts): that
    # one is started again, once, and its line says so. A run that reports an error is never repeated.
    $tries = 0
    do {
        $tries++
        # A scenario with a Scene runs that scene instead of the app's main one (a style frame, ADR-294).
        $scene = if ($scenario.Scene) { @("--scene", $scenario.Scene) } else { @() }
        $audio = if ($using:Sound) { @() } else { @('--audio-driver', 'Dummy') }
        $start = [Diagnostics.ProcessStartInfo]::new($using:Godot)
        $start.CreateNoWindow = $true
        $start.UseShellExecute = $false
        if ($IsWindows) { $start.Environment['APPDATA'] = $data }
        elseif ($IsLinux) { $start.Environment['XDG_DATA_HOME'] = $data }
        $start.RedirectStandardOutput = $true
        $start.RedirectStandardError = $true
        foreach ($arg in @('--path', (Join-Path $using:root "src/Apps/$($scenario.App)")) + $audio + $using:adapter +
                @('--write-movie', $movie, '--fixed-fps', $fps, '--quit-after', $scenario.Frames) + $scene + @('--') + $userArgs) {
            $start.ArgumentList.Add($arg)
        }
        $process = [Diagnostics.Process]::Start($start)
        try {
            # Drain both pipes concurrently. A full stderr pipe can otherwise block Godot while the parent waits for stdout.
            $stdout = $process.StandardOutput.ReadToEndAsync()
            $stderr = $process.StandardError.ReadToEndAsync()
            $timedOut = -not $process.WaitForExit($using:TimeoutSeconds * 1000)
            if ($timedOut) {
                $process.Kill($true)
                $process.WaitForExit()
            }
            $exit = $process.ExitCode
            $log = $stdout.Result + $stderr.Result
            if ($timedOut) {
                $log += "`nERROR: $($scenario.Name) exceeded $using:TimeoutSeconds seconds (seed $($scenario.Seed))."
            }
        }
        finally { $process.Dispose() }
    } while ($tries -lt 2 -and $exit -ne 0 -and -not $log.Trim())
    Set-Content (Join-Path $dir 'godot.log') $log
    if (-not $timedOut -and -not $using:Png -and (Test-Path $movie)) {
        # The film is Motion JPEG: every video chunk of its "movi" list is one frame's JPEG file, written out as it is.
        $bytes = [IO.File]::ReadAllBytes($movie)
        $at = 12
        $frame = 0
        while ($at + 8 -le $bytes.Length) {
            $id = [Text.Encoding]::ASCII.GetString($bytes, $at, 4)
            $size = [BitConverter]::ToUInt32($bytes, $at + 4)
            if ($id -eq 'LIST' -and [Text.Encoding]::ASCII.GetString($bytes, $at + 8, 4) -eq 'movi') {
                $at += 12 # into the list: its chunks follow
                continue
            }

            if ($id -in '00db', '00dc') {
                $file = [IO.File]::Create((Join-Path $dir ('frame{0:D8}.jpg' -f $frame++)))
                $file.Write($bytes, $at + 8, $size)
                $file.Dispose()
            }

            $at += 8 + $size + $size % 2
        }
    }

    # By case: a warning's backtrace has frames such as godot_variant_call_error, which are not errors.
    $lines = $log -split "`n"
    $errors = @($lines -cmatch 'ERROR|Unhandled exception|Exception:|WARNING: .* (?:was|were) leaked\b')
    # A guard can still render and log its bone count after falling back to the uncut mesh.
    $staleActors = @($lines -cmatch '^WARNING: Stale actor LOD for ')
    if ($staleActors) {
        $errors += $staleActors
        $errors += "Refresh the app's imports with & `$env:GODOT --headless --audio-driver Dummy --path src/Apps/$($scenario.App) --import, then verify with tools/actor-lod.gd."
    }
    $errors += @(& "$using:root/tools/check-render-device.ps1" -Log $log -Adapter $using:adapter)
    # A click missing its square can otherwise pass without firing a shot or casting a spell.
    if ($null -eq $using:Seed -and $scenario.ExpectedLog -and !$log.Contains($scenario.ExpectedLog)) {
        $errors += "Missing battle outcome: $($scenario.ExpectedLog)"
    }
    if ($scenario.ExpectedField -and !$log.Contains("Battle field: $($scenario.ExpectedField)")) {
        $errors += "Missing battlefield: $($scenario.ExpectedField)"
    }
    if ($scenario.Name -eq 'game-deploy-leave' -and $log.Contains('Battle field:')) {
        $errors += 'Leaving at the width prompt should drain pending art without mounting a field.'
    }
    if ($null -eq $using:Seed -and $scenario.ReloadGate) {
        $gates = @([regex]::Matches($log, '(?m)^Battle gate: (\w+)') | ForEach-Object { $_.Groups[1].Value })
        if (($gates -join ',') -ne 'standing,breached') { $errors += "Expected intact then reloaded broken gate. Found: $gates" }
    }
    if ($scenario.GuardIds) {
        $expected = @($scenario.GuardIds | Sort-Object -Unique)
        $mounted = @([regex]::Matches($log, '(?m)^Map guard: (\S+) [1-9]\d* bones [1-9]\d* triangles\r?$') |
            ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique)
        if (Compare-Object $expected $mounted -CaseSensitive) {
            $errors += "Expected adventure guards: $expected. Found: $mounted"
        }
    }
    if ($scenario.Roster -or $scenario.Phoenix -or $scenario.Pursuit) {
        $rosterIds = if ($scenario.Phoenix) { @('sylvan.phoenix', ($scenario.Counter ?? 'haven.footman')) }
            elseif ($scenario.Pursuit) { @('academy.iron-golem', $scenario.Pursuit) }
            else { $scenario.Roster }
        $expected = @(foreach ($id in $rosterIds) { "$id rig" })
        $actors = @([regex]::Matches($log, '(?m)^Battle actor: (\S+ (?:guard|rig|fallback))\r?$') | ForEach-Object { $_.Groups[1].Value })
        if (Compare-Object $expected $actors -CaseSensitive) {
            $errors += "Expected battle models: $expected. Found: $actors"
        }
    }
    if ($scenario.Name -in 'game-battle-pad','game-battle-pad-720p') {
        $saved = if (Test-Path $settings) { Get-Content -Raw -LiteralPath $settings | ConvertFrom-Json }
        if ($saved.interface.battleGrid -ne $false -or $saved.interface.battleReach -ne $true) {
            $errors += 'The controller should switch off only the battlefield grid.'
        }
    }
    if ($scenario.Name -eq 'editor-ui-scale-min') {
        $preferencesPath = Join-Path $dir 'editor-settings.cfg'
        $savedPreferences = if (Test-Path $preferencesPath) { [IO.File]::ReadAllText($preferencesPath) } else { '' }
        if ($savedPreferences -notmatch '(?m)^ui_scale\s*=\s*200\s*$') {
            $errors += 'The 720p editor fallback overwrote the saved 200 % UI-scale preference.'
        }
    }
    if ($scenario.Args -like '--budget*') {
        $samples = @($log -split "\n" | Where-Object { $_ -match '^Budget \[' })
        if (!($samples -match 'triangles [1-9]')) { $errors += 'No rendered scene budget samples were logged.' }
        # The overlay also reports time. Only counts are portable between machines.
        $errors += @($samples | Where-Object { $_ -match '(triangles|draw calls|video memory)[^;]* OVER' })
    }
    $ok = $exit -eq 0 -and -not $errors
    $seconds = '{0,5:N1}s' -f $started.Elapsed.TotalSeconds
    if ($tries -gt 1) { $seconds += ' (second start)' }
    if ($ok) {
        Write-Host "ok    $seconds  $($scenario.Name)  ($dir)"
    }
    else {
        Write-Host "FAIL  $seconds  $($scenario.Name)  (seed $($scenario.Seed), exit code $exit, $(Join-Path $dir 'godot.log'))"
        $errors | ForEach-Object { Write-Host "      $_" }
    }

    $ok
}

# Movie Maker records at the project's window size whatever --resolution says: a scenario with a Resolution runs with that size in an
# override.cfg beside its app's project.godot, which every scenario of the app reads, so the scenarios run in groups of one size each.
Remove-Item (Join-Path $root 'src/Apps/*/override.cfg') -ErrorAction SilentlyContinue # one a killed run left behind
$results = foreach ($group in $selected | Group-Object { "$($_.Resolution)" }) {
    $overrides = @()
    if ($group.Name) {
        $width, $height = $group.Name -split 'x'
        foreach ($app in $group.Group.App | Sort-Object -Unique) {
            $override = Join-Path $root "src/Apps/$app/override.cfg"
            Set-Content $override "[display]`nwindow/size/window_width_override=$width`nwindow/size/window_height_override=$height"
            $overrides += $override
        }
    }

    try {
        # Keep timing-sensitive hover scenarios separate from the parallel group.
        $group.Group | Where-Object { $_.Input -notmatch ':move:' } |
            ForEach-Object -ThrottleLimit ([Math]::Max(1, $Jobs)) -Parallel $run
        $group.Group | Where-Object { $_.Input -match ':move:' } |
            ForEach-Object -ThrottleLimit 1 -Parallel $run
    }
    finally { $overrides | Remove-Item -ErrorAction SilentlyContinue }
}

$failed = @($results | Where-Object { -not $_ }).Count
Write-Host ('{0} scenario(s), {1} failed, {2:N0}s' -f $selected.Count, $failed, $watch.Elapsed.TotalSeconds)
if ($failed -gt 0) { throw "$failed smoke scenario(s) failed." }
