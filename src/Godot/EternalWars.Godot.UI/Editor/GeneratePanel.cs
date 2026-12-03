using EternalWars.Godot.Shared.Controls;
using System.Globalization;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Generation;
using Godot;

namespace EternalWars.Godot.UI.Editor;

/// <summary>A template the editor can generate from: what the panel offers for it (its start slots are named by <see cref="SlotNames"/>).</summary>
public sealed record GeneratorTemplate(string Name, string Description, IReadOnlyList<int> Sizes, int MinPlayers, int MaxHeroes, IReadOnlyList<string> SlotNames);

/// <summary>
/// What the designer asked for: the template (index into the panel's list), size, seed, the number of players (the first slots), a town per slot
/// that has one picked (the others are drawn from the seed), the hero limit (null = the template's), the players' kinds from the new-map wizard
/// (<see cref="Humans"/>, by slot: false for a computer player; null = the template's, ADR-259) and the map's monster strength (RMG-17, ADR-420).
/// </summary>
public sealed record GenerateRequest(
    int Template, int Size, ulong Seed, int Players, IReadOnlyDictionary<int, string> Towns, int? MaxHeroes, IReadOnlyList<bool>? Humans = null,
    MapMonsterStrength Monsters = MapMonsterStrength.Normal);

/// <summary>
/// "Generate from template" (ADR-087, ADR-064): template, size, seed, players, a town per player, the hero limit and the monster strength. "Generate" hands the request to
/// the app, which generates a new editable map like "New" (a new undo history) or returns why it cannot (shown here). The app passes the last
/// request back when it rebuilds the panel, so the settings stay.
/// </summary>
public partial class GeneratePanel : VBoxContainer
{
    private const string Random = "Random";

    private readonly OptionButton _template = new();
    private readonly Label _description = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.GenerateTextWidth) };
    private readonly OptionButton _size = new();
    private readonly LineEdit _seed = new() { CustomMinimumSize = UiSizes.Width(UiSizes.SeedFieldWidth) };
    private readonly SpinBox _players = new() { MinValue = 1, MaxValue = 8, Step = 1 };
    private readonly SpinBox _maxHeroes = new() { MinValue = 1, MaxValue = 8, Step = 1, Prefix = "at most", Suffix = "heroes per player", CustomMinimumSize = UiSizes.Width(260) };
    private readonly OptionButton _monsters = new() { TooltipText = "The map's monster strength (as in HoMM3): weak halves every guard, strong makes it half as strong again." };
    private readonly GridContainer _towns = new() { Columns = 2 };
    private readonly Label _message = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.GenerateTextWidth) };
    private readonly List<OptionButton> _townChoices = [];
    private IReadOnlyList<GeneratorTemplate> _templates = [];
    private Func<GenerateRequest, string?> _generate = _ => null;

    /// <summary>The players' kinds the new-map wizard chose (ADR-259), kept for the next Generate; null = the template's.</summary>
    private IReadOnlyList<bool>? _humans;

    /// <summary>
    /// Binds the templates and the generate callback (it returns null when a map was generated, else the reason). <paramref name="last"/> is the
    /// previous request, restored in the controls.
    /// </summary>
    public void Bind(IReadOnlyList<GeneratorTemplate> templates, Func<GenerateRequest, string?> generate, GenerateRequest? last = null)
    {
        _templates = templates;
        _generate = generate;
        AddChild(new Label { Text = "Generate a new map from a template. It replaces the open map (save it first).", AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.GenerateTextWidth) });
        foreach (var template in templates)
        {
            _template.AddItem(template.Name);
        }

        _template.ItemSelected += _ =>
        {
            _humans = null; // the wizard's kinds were for its template
            ShowTemplate(null);
        };
        Row("Template", _template);
        AddChild(_description);
        Row("Size", _size);
        _seed.Text = (last?.Seed ?? (ulong)System.Random.Shared.NextInt64()).ToString(CultureInfo.InvariantCulture);
        var reroll = new Button { Text = "New seed" }.WithIcon(UiIcon.NewSeed, keepText: true);
        reroll.Pressed += () => _seed.Text = ((ulong)System.Random.Shared.NextInt64()).ToString(CultureInfo.InvariantCulture);
        Row("Seed", _seed, reroll);
        _players.ValueChanged += _ => ShowTowns(null);
        Row("Players", _players);
        Row("Hero limit", _maxHeroes);
        foreach (var strength in MapMonsters.Choices)
        {
            _monsters.AddItem(strength.ToString(), (int)strength);
        }

        _monsters.Select(_monsters.GetItemIndex((int)(last?.Monsters ?? MapMonsterStrength.Normal)));
        Row("Monsters", _monsters);
        AddChild(new Label { Text = "Towns (a start zone is painted in its town's terrain):" });
        AddChild(_towns);
        var button = new Button { Text = "Generate" }.WithIcon(UiIcon.Generate, keepText: true);
        button.Pressed += Generate;
        AddChild(button);
        AddChild(_message);

        if (templates.Count > 0)
        {
            _template.Select(last is { } request && request.Template < templates.Count ? request.Template : 0);
            _humans = last?.Humans;
            ShowTemplate(last);
        }
    }

    /// <summary>
    /// The new-map wizard's end (ADR-259): the template, its size and the players, with their kinds by slot; the seed stays. Generate is pressed by
    /// the designer.
    /// </summary>
    public void Preset(int template, int size, int players, IReadOnlyList<bool> humans)
    {
        if (template < 0 || template >= _templates.Count)
        {
            return;
        }

        _template.Select(template);
        _humans = humans;
        var seed = ulong.TryParse(_seed.Text.Trim(), CultureInfo.InvariantCulture, out var kept) ? kept : 0;
        ShowTemplate(new GenerateRequest(template, size, seed, players, new Dictionary<int, string>(), null, humans));
        _message.Text = "Set by the new-map wizard: press Generate.";
    }

    /// <summary>Shows a message under the button (the app's report on the last generation).</summary>
    public void ShowMessage(string text) => _message.Text = text;

    private GeneratorTemplate? Selected => _template.Selected >= 0 && _template.Selected < _templates.Count ? _templates[_template.Selected] : null;

    private void Row(string label, params Control[] controls)
    {
        var row = new HBoxContainer();
        row.AddChild(new Label { Text = label, CustomMinimumSize = UiSizes.Width(UiSizes.FormLabelWidth) });
        foreach (var control in controls)
        {
            row.AddChild(control);
        }

        AddChild(row);
    }

    /// <summary>The template's sizes, player range and hero limit; <paramref name="last"/> restores a request for this template.</summary>
    private void ShowTemplate(GenerateRequest? last)
    {
        if (Selected is not { } template)
        {
            return;
        }

        _description.Text = template.Description;
        _size.Clear();
        foreach (var size in template.Sizes)
        {
            _size.AddItem($"{size}×{size}", size);
        }

        var sizeIndex = last is null ? -1 : template.Sizes.ToList().IndexOf(last.Size);
        _size.Select(sizeIndex >= 0 ? sizeIndex : template.Sizes.Count / 2);
        _players.MinValue = template.MinPlayers;
        _players.MaxValue = template.SlotNames.Count;
        _players.SetValueNoSignal(last?.Players ?? template.SlotNames.Count);
        _maxHeroes.Value = last?.MaxHeroes ?? template.MaxHeroes;
        ShowTowns(last);
    }

    /// <summary>A town choice per player: "Random" or a playable town.</summary>
    private void ShowTowns(GenerateRequest? last)
    {
        if (Selected is not { } template)
        {
            return;
        }

        var kept = _townChoices.Select(c => c.Selected).ToList();
        _towns.ClearChildren(detach: true);

        _townChoices.Clear();
        for (var slot = 0; slot < (int)_players.Value; slot++)
        {
            var computer = _humans is { } humans && slot < humans.Count && !humans[slot];
            _towns.AddChild(new Label { Text = template.SlotNames[slot] + (computer ? " (computer)" : ""), CustomMinimumSize = UiSizes.Width(UiSizes.FormLabelWidth) });
            var town = new OptionButton();
            town.AddItem(Random);
            foreach (var type in BuiltInMapObjects.PlayableTowns)
            {
                if (Heraldry.Crest(type, UiIcons.ButtonSize) is { } crest)
                {
                    town.AddIconItem(crest, type.Value); // each faction with its crest, as the town inspector shows them (ADR-281)
                }
                else
                {
                    town.AddItem(type.Value);
                }
            }

            var picked = last?.Towns.GetValueOrDefault(slot) is { } lastTown ? BuiltInMapObjects.PlayableTowns.ToList().IndexOf(lastTown) + 1 : slot < kept.Count ? kept[slot] : 0;
            town.Select(Math.Max(0, picked));
            _towns.AddChild(town);
            _townChoices.Add(town);
        }
    }

    private void Generate()
    {
        if (Selected is not { } template)
        {
            return;
        }

        if (!ulong.TryParse(_seed.Text.Trim(), CultureInfo.InvariantCulture, out var seed))
        {
            _message.Text = "Enter a numeric seed.";
            return;
        }

        var towns = _townChoices.Select((choice, slot) => (choice.Selected, slot))
            .Where(c => c.Selected > 0)
            .ToDictionary(c => c.slot, c => BuiltInMapObjects.PlayableTowns[c.Selected - 1].Value);
        var maxHeroes = (int)_maxHeroes.Value == template.MaxHeroes ? (int?)null : (int)_maxHeroes.Value;
        _message.Text = _generate(new GenerateRequest(
            _template.Selected, _size.GetSelectedId(), seed, (int)_players.Value, towns, maxHeroes, _humans, (MapMonsterStrength)_monsters.GetSelectedId())) ?? "";
    }
}
