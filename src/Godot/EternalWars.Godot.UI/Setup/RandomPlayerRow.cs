using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>What was chosen on a random map's player row, carried to another slot when a player before it is removed (ADR-225).</summary>
internal sealed record RandomPlayerChoice(int Controller, string? Town, string? Hero, string? Dwelling, int Team, int Colour);

/// <summary>The controls of one player of a random map.</summary>
internal sealed class RandomPlayerRow
{
    private const string Random = "Random";

    private readonly int _slot;
    private readonly bool _teamsLocked;
    private readonly bool _picksDwelling;
    private IReadOnlyList<CreatureDefinition> _dwellings = [];

    public RandomPlayerRow(int slot, RandomMapSlot setup, bool teamsLocked, bool lan)
    {
        _slot = slot;
        _teamsLocked = teamsLocked;
        _picksDwelling = setup.PicksTier1Dwelling;
        Control = lan
            ? SeatControllers.Lan(setup.HumanByDefault ? SeatControllers.Here : setup.HumanAllowed ? SeatControllers.Remote : SeatControllers.Computer, setup.HumanAllowed)
            : SeatControllers.HumanOrComputer(setup.HumanByDefault, setup.HumanAllowed);
        if (!setup.HumanAllowed)
        {
            Control.TooltipText = "This start is for computer players only.";
        }

        Dwelling.AddItem(Random);
        Dwelling.Disabled = true;
        Dwelling.TooltipText = DwellingTip();
        Team.Value = setup.Team;
        Team.Editable = !teamsLocked;
    }

    public OptionButton Control { get; }

    /// <summary>The player's slot (and player number) on the template.</summary>
    public int Slot => _slot;

    public CrestPicker Town { get; } = new();

    public HeroPicker Hero { get; } = new();

    public OptionButton Dwelling { get; } = new() { CustomMinimumSize = new Vector2(120, 0) };

    public SpinBox Team { get; } = new() { MinValue = 0, MaxValue = GameState.MaxPlayers - 1, Step = 1 };

    private string? SelectedTown => Town.Town;

    public RandomMapPlayer Player => new(
        _slot,
        IsHuman,
        SelectedTown,
        Hero.HeroId,
        _teamsLocked ? null : (int)Team.Value,
        Dwelling.Selected <= 0 || Dwelling.Selected > _dwellings.Count ? (Core.Domain.Common.CreatureId?)null : _dwellings[Dwelling.Selected - 1].Id);

    private bool IsHuman => Control.GetSelectedId() != SeatControllers.Computer;

    /// <summary>The town, hero and team chosen, in words (a LAN lobby's colour).</summary>
    public string Details =>
        $"{(SelectedTown is { } town ? CrestPicker.NameOf(town) : Random)} town, {Hero.Description}"
        + (_teamsLocked ? "" : $", team {(int)Team.Value}");

    /// <summary>The row's choices, with the player's <paramref name="colour"/>.</summary>
    public RandomPlayerChoice Choice(int colour) => new(
        Control.GetSelectedId(), SelectedTown, Player.Hero, Player.Tier1Dwelling?.Value, (int)Team.Value, colour);

    /// <summary>
    /// Takes another row's choices: the controller when this slot allows it, the town, then the hero and dwelling when this slot offers them, and
    /// the team unless the template locks it.
    /// </summary>
    public void Apply(RandomPlayerChoice choice, Func<string, IReadOnlyList<HeroDefinition>> heroesOf, Func<string, IReadOnlyList<CreatureDefinition>> tier1Of)
    {
        if (Control.GetItemIndex(choice.Controller) is var index and >= 0 && !Control.IsItemDisabled(index))
        {
            Control.Select(index);
        }

        Town.Town = choice.Town;
        ShowHeroes(heroesOf);
        ShowDwellings(tier1Of);
        Hero.HeroId = choice.Hero;

        if (choice.Dwelling is { } dwelling && _dwellings.ToList().FindIndex(d => d.Id == dwelling) is var dwellingAt and >= 0)
        {
            Dwelling.Select(dwellingAt + 1);
        }

        if (!_teamsLocked)
        {
            Team.Value = choice.Team;
        }
    }

    /// <summary>
    /// The dwelling choice (RMG-7): "Random" and the town's tier-1 dwellings, for a human player with a picked town whose start zone gives
    /// no tier-1 dwelling of its own; otherwise only "Random" (a computer player's is always drawn).
    /// </summary>
    public void ShowDwellings(Func<string, IReadOnlyList<CreatureDefinition>> tier1Of)
    {
        Dwelling.Clear();
        Dwelling.AddItem(Random);
        _dwellings = _picksDwelling && IsHuman && SelectedTown is { } town ? tier1Of(town) : [];
        foreach (var line in _dwellings)
        {
            Dwelling.AddItem(line.Name);
        }

        Dwelling.Disabled = _dwellings.Count == 0;
        Dwelling.TooltipText = DwellingTip();
        Dwelling.Select(0);
    }

    private string DwellingTip() =>
        !_picksDwelling ? "This start town already has its tier-1 dwelling."
        : !IsHuman ? "A computer player's tier-1 dwelling is drawn at random."
        : SelectedTown is null ? "Pick a town to choose its tier-1 dwelling."
        : "The tier-1 dwelling the start town begins with.";

    /// <summary>The hero choice follows the town: its heroes' portraits, or Random (<see cref="HeroPicker"/>); a random town leaves only a random hero.</summary>
    public void ShowHeroes(Func<string, IReadOnlyList<HeroDefinition>> heroesOf) =>
        Hero.Heroes = SelectedTown is { } town ? heroesOf(town) : [];
}
