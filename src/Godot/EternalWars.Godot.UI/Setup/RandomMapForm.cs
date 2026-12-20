using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>
/// A random map template's setup on the new-game screen (ADR-086): the size, the hero limit (the template's by default, ADR-068; none for a
/// tournament, whose is 1, ADR-366), the monster strength (RMG-17, ADR-420) and the players in the <see cref="PlayerTable"/>, "Add a player"
/// adding one and each row's "Remove" taking it away within the template's range (ADR-225), each human or computer, town (a crest), hero (a
/// portrait, ADR-433), the start town's tier-1 dwelling (a human player with a picked town, when the start zone gives none; RMG-7) and team (unless
/// the template locks them).
/// </summary>
internal sealed class RandomMapForm(PlayerTable table)
{
    private readonly HBoxContainer _sizeRow = new();
    private readonly OptionButton _size = new();
    private readonly SpinBox _maxHeroes = new() { MinValue = 1, MaxValue = ScenarioRules.HeroLimit, Step = 1 };
    private readonly HBoxContainer _heroLimit = new();
    private readonly OptionButton _monsters = new();
    private readonly HBoxContainer _monsterRow = new();
    private readonly Button _addPlayer = new Button { Text = Texts.Key("setup.add-player"), FocusMode = Control.FocusModeEnum.None }.WithIcon(UiIcon.Plus);
    private readonly List<RandomPlayerRow> _rows = [];
    private readonly VBoxContainer _settings = new() { Visible = false };
    private RandomMapChoice? _template;
    private int _count;
    private bool _settingsBuilt;

    /// <summary>The heroes a player of a town can pick.</summary>
    public Func<string, IReadOnlyList<HeroDefinition>> HeroesOf { get; set; } = _ => [];

    /// <summary>The tier-1 dwellings a start town of a town type can begin with.</summary>
    public Func<string, IReadOnlyList<CreatureDefinition>> Tier1Of { get; set; } = _ => [];

    /// <summary>A setting or a player's choice changed.</summary>
    public event Action? Changed;

    /// <summary>The map size, e.g. "72×72".</summary>
    public string SizeText => _size.GetItemText(_size.Selected);

    public int MaxHeroes => (int)_maxHeroes.Value;

    /// <summary>The template's generation settings, separate from player seats and general game rules.</summary>
    public VBoxContainer Settings()
    {
        if (!_settingsBuilt)
        {
            _settings.AddThemeConstantOverride("separation", UiSpacing.Row);
            _settings.AddChild(new Label { Text = Texts.Key("setup.generation-settings"), ThemeTypeVariation = UiTheme.HeadingLabel });
            var choices = new HFlowContainer();
            choices.AddThemeConstantOverride("h_separation", UiSpacing.Section);
            choices.AddThemeConstantOverride("v_separation", UiSpacing.Row);
            choices.AddChild(SizeRow());
            choices.AddChild(HeroLimitRow());
            choices.AddChild(MonsterRow());
            _settings.AddChild(choices);
            _settingsBuilt = true;
        }

        return _settings;
    }

    /// <summary>The size row in the generation settings.</summary>
    public HBoxContainer SizeRow()
    {
        _sizeRow.AddThemeConstantOverride("separation", UiSpacing.Section);
        _sizeRow.AddRow(Texts.Key("setup.size"), _size);
        _size.ItemSelected += _ => Changed?.Invoke();
        return _sizeRow;
    }

    /// <summary>The template's hero limit, when it applies.</summary>
    public HBoxContainer HeroLimitRow()
    {
        _maxHeroes.TooltipText = Texts.Key("setup.hero-limit.tip");
        _maxHeroes.ValueChanged += _ => Changed?.Invoke();
        _maxHeroes.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _heroLimit.AddRow(Texts.Key("setup.hero-limit"), _maxHeroes);
        _heroLimit.GetChild<HBoxContainer>(0).AddChild(new Label { Text = Texts.Key("setup.heroes-per-player") });
        return _heroLimit;
    }

    /// <summary>The map's monster strength (RMG-17, ADR-420), beside the difficulty, as in HoMM3: it scales every guard the generator places.</summary>
    public HBoxContainer MonsterRow()
    {
        _monsters.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        foreach (var strength in Core.Generation.MapMonsters.Choices)
        {
            _monsters.AddItem(Texts.Key($"setup.monsters.{strength.ToString().ToLowerInvariant()}"), (int)strength);
        }

        _monsters.Select(_monsters.GetItemIndex((int)Core.Generation.MapMonsterStrength.Normal));
        _monsters.TooltipText = Texts.Key("setup.monster-strength.tip");
        _monsters.ItemSelected += _ => Changed?.Invoke();
        _monsterRow.AddRow(Texts.Key("setup.monster-strength"), _monsters);
        return _monsterRow;
    }

    /// <summary>"Add a player", under the players.</summary>
    public Button AddPlayerButton()
    {
        _addPlayer.TooltipText = Texts.Key("setup.add-player.tip");
        _addPlayer.Pressed += () => ShowRows(Choices().Take(_count + 1).ToList(), _count + 1);
        return _addPlayer;
    }

    /// <summary>
    /// Shows <paramref name="template"/>'s settings, at their defaults (the middle size, the template's hero limit), and its every slot as a player
    /// with its defaults; hides them all without a template.
    /// </summary>
    public void Show(RandomMapChoice? template)
    {
        _template = template;
        _settings.Visible = template is not null;
        _heroLimit.Visible = template is { Tournament: false }; // a tournament's is 1 (ADR-366)
        if (template is null)
        {
            _addPlayer.Visible = false;
            return;
        }

        _size.Clear();
        foreach (var size in template.Sizes)
        {
            _size.AddItem($"{size}×{size}", size);
        }

        _size.Select(template.Sizes.Count / 2);
        _count = template.Slots.Count;
        _maxHeroes.SetValueNoSignal(template.MaxHeroes);
        ShowRows([]);
    }

    /// <summary>Forgets the players' rows (the table is cleared with them).</summary>
    public void Clear() => _rows.Clear();

    /// <summary>The town, hero and team of the player in row <paramref name="index"/> in words; null past the rows.</summary>
    public string? Details(int index) => index < _rows.Count ? _rows[index].Details : null;

    /// <summary>What the generator is asked for with <paramref name="options"/>; the hero limit only when it is not the template's.</summary>
    public RandomMapRequest Request(RandomMapChoice template, GameOptions options)
    {
        var maxHeroes = MaxHeroes;
        return new RandomMapRequest(
            _size.GetSelectedId(), _rows.Select(p => p.Player).ToList(), options, maxHeroes == template.MaxHeroes ? null : maxHeroes,
            (Core.Generation.MapMonsterStrength)_monsters.GetSelectedId());
    }

    private List<RandomPlayerChoice> Choices() => [.. _rows.Select(r => r.Choice(table.ColourOf(new PlayerId(r.Slot))))];

    /// <summary>Removes the player in <paramref name="slot"/>: the players after it move up one slot, with their choices.</summary>
    private void RemovePlayer(int slot)
    {
        var kept = _rows.Where(r => r.Slot != slot).Select(r => r.Choice(table.ColourOf(new PlayerId(r.Slot)))).ToList();
        ShowRows(kept, kept.Count);
    }

    /// <summary>
    /// The template's first slots, one row each: colour, human or computer, town, hero (of that town), tier-1 dwelling (of that town), team, and
    /// "Remove" while there are more than the template's fewest. Row i takes <paramref name="choices"/>[i] when given (a player that stays), else
    /// the slot's defaults and the first colour nobody has.
    /// </summary>
    private void ShowRows(IReadOnlyList<RandomPlayerChoice> choices, int? count = null)
    {
        Changed?.Invoke();
        table.Clear();
        _rows.Clear();
        if (_template is not { } template)
        {
            return;
        }

        _count = Math.Clamp(count ?? _count, template.MinPlayers, template.Slots.Count);
        var removable = _count > template.MinPlayers;
        _addPlayer.Visible = _count < template.Slots.Count;
        table.Header([
            Texts.Key("setup.faction-town"), Texts.Key("setup.hero"), Texts.Key("setup.starting-bonus"),
            template.TeamsLocked ? Texts.Key("setup.team.locked") : Texts.Key("setup.team"),
        ], blank: removable);

        var colours = Enumerable.Range(0, _count).Select(i => i < choices.Count ? choices[i].Colour : -1).ToList();
        for (var i = 0; i < _count; i++)
        {
            if (colours[i] < 0)
            {
                var own = i % Core.Domain.Players.Player.ColourCount;
                colours[i] = !colours.Contains(own) ? own
                    : Enumerable.Range(0, Core.Domain.Players.Player.ColourCount).First(c => !colours.Contains(c));
            }
        }

        for (var i = 0; i < _count; i++)
        {
            AddRow(template, i, choices, colours[i], removable);
        }
    }

    /// <summary>Row <paramref name="i"/>: <paramref name="choices"/>[i] when given, else the slot's defaults with a team nobody kept.</summary>
    private void AddRow(RandomMapChoice template, int i, IReadOnlyList<RandomPlayerChoice> choices, int colour, bool removable)
    {
        var slot = template.Slots[i];
        var row = new RandomPlayerRow(i, slot, template.TeamsLocked, table.Lan is not null);
        if (i < choices.Count)
        {
            row.Apply(choices[i], HeroesOf, Tier1Of);
        }
        else if (!template.TeamsLocked
                 && choices.Take(_count).Select(c => c.Team).Concat(_rows.Select(r => (int)r.Team.Value)).ToHashSet() is var taken
                 && taken.Contains((int)row.Team.Value))
        {
            // A player added after others moved up a place: a team of its own, not one a moved player kept.
            row.Team.Value = Enumerable.Range(0, GameState.MaxPlayers).First(t => !taken.Contains(t));
        }

        table.AddPlayer(new PlayerId(i), slot.Name, colour, row.Control);
        table.Grid.AddChild(row.Town);
        table.Grid.AddChild(row.Hero);
        table.Grid.AddChild(row.Dwelling);
        table.Grid.AddChild(row.Team);
        if (removable)
        {
            var remove = new Button { Text = Texts.Line("setup.remove-player", ("player", slot.Name)), FocusMode = Control.FocusModeEnum.None }.WithIcon(UiIcon.Minus);
            remove.TooltipText = Texts.Key("setup.remove-player.tip");
            remove.Pressed += () => RemovePlayer(i);
            table.Grid.AddChild(remove);
        }

        row.Control.ItemSelected += _ =>
        {
            row.ShowDwellings(Tier1Of);
            Changed?.Invoke();
        };
        row.Town.Changed += () =>
        {
            row.ShowHeroes(HeroesOf);
            row.ShowDwellings(Tier1Of);
            Changed?.Invoke();
        };
        row.Hero.Changed += () => Changed?.Invoke();
        row.Dwelling.ItemSelected += _ => Changed?.Invoke();
        row.Team.ValueChanged += _ => Changed?.Invoke();
        _rows.Add(row);
    }
}
