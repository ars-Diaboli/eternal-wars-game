# Keep the crowded siege identical in the scripted camera checks and real-time spell probe.
$crowdedRoster = @('haven.archer','haven.pikeman','haven.griffin','haven.monk','sylvan.phoenix','necropolis.bone-dragon','haven.footman',
    'haven.monk','haven.archer','haven.griffin','haven.pikeman','haven.footman','haven.guardian','haven.crusader')

function Set-BattleRoster($Fixture, $Roster) {
    $cut = [int][Math]::Ceiling($Roster.Count / 2)
    $stacks = @(for ($i = 0; $i -lt $Roster.Count; $i++) {
        @{ slot = $i % $cut; creature = $Roster[$i]; count = 100 + $i }
    })
    $Fixture.heroes[0].army = @($stacks[0..($cut - 1)])
    $Fixture.objects[0].garrison = @($stacks[$cut..($stacks.Count - 1)])
}
