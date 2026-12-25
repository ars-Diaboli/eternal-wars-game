using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Generation;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.UI.Editor.Tools;
using Godot;
using static EternalWars.Godot.UI.Editor.Template.TemplateEditorControls;

namespace EternalWars.Godot.UI.Editor.Template;

/// <summary>
/// One selected zone in the template editor's inspector (ADR-070 RMG-10, ADR-117): its id and type, a start zone's slot, team and towns, its
/// size, level, neutral towns, monsters, mine guards and obstacles, its mirror (ADR-272), mines, piles and obelisks, treasure bands (ADR-418),
/// terrains and town types, a start zone's buildings and dwellings (ADR-030), the presets (ADR-273) and Remove. A change that alters which rows show (the type, a preset) shows the
/// inspector again through <paramref name="showInspector"/>.
/// </summary>
internal sealed class ZoneInspector(
    TemplateInspectorForm form, TemplateEditorSession session, TemplateGraphView graph, TemplateGraphEdits edits, ZonePresetMenus presets,
    Action<string> say, Action showInspector)
{
    public void Show(string id)
    {
        var z = session.Template.Zone(id)!;
        form.Heading(Texts.Line("template.zone.title", ("zone", z.Id)));
        ShowIdentity(id, z);
        ShowSettings(id, z);
        ShowAtmosphere(id, z);
        ShowMirror(id, z);
        ShowMines(id, z);
        ShowTreasure(id, z);
        form.Heading(Texts.Line("template.zone.terrains-towns"));
        var passable = Enum.GetValues<TerrainType>().Where(session.Content.Terrains.IsPassable).ToList();
        form.Ticks(Texts.Line("template.zone.terrains"), passable, z.Terrains ?? [], v => Zone(id, x => x with { Terrains = v.Count == 0 ? null : v }));
        form.Ticks(Texts.Line("template.zone.neutral-types"), [.. BuiltInMapObjects.PlayableTowns.Select(t => t.Value)], z.TownTypes ?? [],
            v => Zone(id, x => x with { TownTypes = v.Count == 0 ? null : v }), t => BuiltInMapObjects.TownName(t));
        if (z.Type is ZoneType.PlayerStart or ZoneType.AiStart)
        {
            ShowStartBuildings(id, z);
            ShowStartDwellings(id, z);
        }

        ShowPresets(id);
        Button(form.Box, Texts.Line("template.zone.remove"), () => say(edits.Delete()));
    }

    private void Zone(string id, Func<TemplateZone, TemplateZone> change)
    {
        if (session.Template.Zone(id) is { } zone)
        {
            session.UpdateZone(change(zone));
        }
    }

    /// <summary>The id (a rename keeps the zone selected), the type, and a start zone's slot, team and towns.</summary>
    private void ShowIdentity(string id, TemplateZone z)
    {
        form.Text(Texts.Line("template.zone.id"), z.Id, v =>
        {
            if (v.Trim() != id && session.RenameZone(id, v))
            {
                graph.Select(GraphSelection.Of(v.Trim()));
            }
        });
        form.Choice(Texts.Line("template.zone.type"), Enum.GetValues<ZoneType>(), z.Type, v =>
        {
            Zone(id, x => v is ZoneType.PlayerStart or ZoneType.AiStart
                ? x with { Type = v, Owner = x.Owner ?? FreeSlot(), PlayerTowns = x.PlayerTowns.Min < 1 ? CountRange.Exactly(1) : x.PlayerTowns }
                : x with { Type = v, Owner = null, Team = null, PlayerTowns = CountRange.None, StartBuildings = null, StartDwellings = null });
            showInspector();
        }, icon: t => ZoneIcon(t));
        if (z.Type is ZoneType.PlayerStart or ZoneType.AiStart)
        {
            form.Spin(Texts.Line("template.zone.slot"), (z.Owner ?? 0) + 1, 1, 8, v => Zone(id, x => x with { Owner = v - 1 }));
            form.Spin(Texts.Line("template.zone.team"), (z.Team ?? -1) + 1, 0, 8, v => Zone(id, x => x with { Team = v == 0 ? null : v - 1 }),
                tooltip: Texts.Line("template.zone.team-tip"));
            form.Spin(Texts.Line("template.zone.player-towns-from"), z.PlayerTowns.Min, 1, 4,
                v => Zone(id, x => x with { PlayerTowns = new CountRange(v, Math.Max(v, x.PlayerTowns.Max)) }));
            form.Spin(Texts.Line("template.zone.player-towns-to"), z.PlayerTowns.Max, 1, 4,
                v => Zone(id, x => x with { PlayerTowns = new CountRange(Math.Min(v, x.PlayerTowns.Min), v) }));
        }
    }

    private void ShowAtmosphere(string id, TemplateZone z)
    {
        var air = z.Atmosphere ?? new ZoneAtmosphere();
        void Change(Func<ZoneAtmosphere, ZoneAtmosphere> edit) =>
            Zone(id, x => x with { Atmosphere = edit(x.Atmosphere ?? new ZoneAtmosphere()) });

        form.Heading(Texts.Line("air.tool"));
        form.Check(Texts.Line("air.random"), z.RandomAtmosphere == true, v =>
        {
            Zone(id, x => x with { RandomAtmosphere = v ? true : null });
            showInspector();
        });
        if (z.RandomAtmosphere != true)
        {
            form.Choice(Texts.Line("air.preset"), Enum.GetValues<AtmospherePreset>(), air.Preset,
                v => Change(a => a with { Preset = v }), AtmosphereTool.Caption);
        }

        form.Spin(Texts.Line("air.intensity"), air.Intensity, 0, 100, v => Change(a => a with { Intensity = v }));
        form.Spin(Texts.Line("air.blend"), air.Blend, 1, 12, v => Change(a => a with { Blend = v }));
        form.Spin(Texts.Line("air.variation"), air.Variation, 0, 100, v => Change(a => a with { Variation = v }));
        form.Spin(Texts.Line("air.wind"), air.Wind, 0, 100, v => Change(a => a with { Wind = v }));
        form.Check(Texts.Line("air.week"), air.FollowWeek, v => Change(a => a with { FollowWeek = v }));
        form.Check(Texts.Line("air.particles"), air.Particles, v => Change(a => a with { Particles = v }));
        form.Check(Texts.Line("air.sound"), air.Sound, v => Change(a => a with { Sound = v }));
    }

    private void ShowSettings(string id, TemplateZone z)
    {
        form.Spin(Texts.Line("template.zone.size"), z.Size, 1, 20, v => Zone(id, x => x with { Size = v }));
        form.Spin(Texts.Line("template.zone.level"), z.Level, 0, 1, v => Zone(id, x => x with { Level = v }), tooltip: Texts.Line("template.zone.level-tip"));
        form.Spin(Texts.Line("template.zone.neutral-towns-from"), z.NeutralTowns.Min, 0, 4,
            v => Zone(id, x => x with { NeutralTowns = new CountRange(v, Math.Max(v, x.NeutralTowns.Max)) }));
        form.Spin(Texts.Line("template.zone.neutral-towns-to"), z.NeutralTowns.Max, 0, 4,
            v => Zone(id, x => x with { NeutralTowns = new CountRange(Math.Min(v, x.NeutralTowns.Min), v) }));
        form.Choice(Texts.Line("template.zone.monsters"), Enum.GetValues<MonsterStrength>(), z.Monsters, v => Zone(id, x => x with { Monsters = v }),
            icon: m => StrengthIcon(m));
        form.Choice(Texts.Line("template.zone.mine-guards"), Enum.GetValues<MineGuarding>(), z.MineGuards, v => Zone(id, x => x with { MineGuards = v }));
        form.Choice(Texts.Line("template.zone.obstacles"), Enum.GetValues<ObstacleDensity>(), z.Obstacles, v => Zone(id, x => x with { Obstacles = v }));
    }

    /// <summary>Which zone it mirrors, the zones in sync with it, and Break mirror or Make mirror image (ADR-272).</summary>
    private void ShowMirror(string id, TemplateZone z)
    {
        var mirrors = new List<string?> { null };
        mirrors.AddRange(session.Template.Zones.Select(o => (string?)o.Id));
        form.Choice(Texts.Line("template.zone.mirror"), mirrors, z.Mirror, v => Zone(id, x => x with { Mirror = v }),
            v => v ?? Texts.Line("template.zone.own-image"));
        var mirrorRow = form.Row("");
        if (TemplateMirrors.Cycle(session.Template, id) is { } cycle)
        {
            mirrorRow.AddChild(new Label { Text = Texts.Line("template.zone.in-sync", ("zones", string.Join(", ", cycle.Skip(1)))) });
        }

        if (!TemplateMirrors.IsOwnImage(z) || TemplateMirrors.IsNamed(session.Template, id))
        {
            Button(mirrorRow, Texts.Line("template.zone.break-mirror"), () => say(edits.BreakMirror(id)));
        }
        else
        {
            var button = new Button { Text = Texts.Key("template.zone.make-mirror"), Disabled = session.MirrorRefusal([id]) is not null,
                TooltipText = session.MirrorRefusal([id]) ?? "" };
            button.Pressed += () => say(edits.Mirror([id]));
            mirrorRow.AddChild(button);
        }
    }

    private void ShowMines(string id, TemplateZone z)
    {
        form.Heading(Texts.Line("template.zone.mines"));
        foreach (var resource in Enum.GetValues<ResourceType>())
        {
            form.Spin(resource.Name(), z.Mines.GetValueOrDefault(resource), 0, 6, v => Zone(id, x =>
            {
                var mines = x.Mines.ToDictionary(m => m.Key, m => m.Value);
                if (v == 0)
                {
                    mines.Remove(resource);
                }
                else
                {
                    mines[resource] = v;
                }

                return x with { Mines = mines };
            }));
        }

        form.Spin(Texts.Line("template.zone.resource-piles"), z.ExtraPiles, 0, 20, v => Zone(id, x => x with { ExtraPiles = v }));
        form.Spin(Texts.Line("template.zone.obelisks"), z.Obelisks ?? -1, -1, GrailRules.MaxObelisks, v => Zone(id, x => x with { Obelisks = v < 0 ? null : v }),
            tooltip: Texts.Line("template.zone.obelisks-tip"));
    }

    private void ShowTreasure(string id, TemplateZone z)
    {
        form.Heading(Texts.Line("template.zone.treasure"));
        for (var band = 0; band < 3; band++)
        {
            ShowTreasureBand(id, band, band < z.Treasure.Count ? z.Treasure[band] : null);
        }
    }

    /// <summary>A treasure band's row: the least and most value, a count or a density (RMG-21, ADR-418), and how many piles.</summary>
    private void ShowTreasureBand(string id, int at, TreasureBand? current)
    {
        var row = form.Row(Texts.Line("template.zone.band", ("band", at + 1)));
        var low = new SpinBox { MinValue = 100, MaxValue = 50000, Step = 100, Value = current?.MinValue ?? 500 };
        var high = new SpinBox { MinValue = 100, MaxValue = 50000, Step = 100, Value = current?.MaxValue ?? 1500 };
        // RMG-21 (ADR-418): a fixed count of piles, or a density: piles per 500 tiles of the zone, so bigger zones get more.
        var kind = new OptionButton
        {
            TooltipText = Texts.Line("template.zone.band-tip", ("tiles", TreasurePlacer.DensityArea)),
        };
        kind.AddItem(Texts.Line("template.zone.band-count"));
        kind.AddItem(Texts.Line("template.zone.band-density"));
        kind.Select(current?.Density is not null ? 1 : 0);
        var amount = new SpinBox { MinValue = 0, MaxValue = 40, Value = current?.Count ?? current?.Density ?? 0 };
        void Apply()
        {
            if (form.Rebuilding)
            {
                return;
            }

            Zone(id, x =>
            {
                var bands = Enumerable.Range(0, 3).Select(i => i < x.Treasure.Count ? x.Treasure[i] : null).ToList();
                var (lowValue, highValue, piles) = ((int)low.Value, (int)Math.Max(low.Value, high.Value), (int)amount.Value);
                bands[at] = piles < 1 ? null : kind.Selected == 1 ? new TreasureBand(lowValue, highValue, Density: piles) : new TreasureBand(lowValue, highValue, piles);
                var treasure = bands.OfType<TreasureBand>().ToList();
                return treasure.SequenceEqual(x.Treasure) ? x : x with { Treasure = treasure }; // a band left at 0 changes nothing
            });
        }

        low.ValueChanged += _ => Apply();
        high.ValueChanged += _ => Apply();
        kind.ItemSelected += _ => Apply();
        amount.ValueChanged += _ => Apply();
        row.AddChild(low);
        row.AddChild(high);
        row.AddChild(kind);
        row.AddChild(amount);
    }

    /// <summary>A start zone's buildings besides the default start, each at a level (0: not built; ADR-030).</summary>
    private void ShowStartBuildings(string id, TemplateZone z)
    {
        form.Heading(Texts.Line("template.zone.start-buildings"));
        var catalog = session.Content.Buildings;
        var grid = new GridContainer { Columns = 4 };
        form.Box.AddChild(grid);
        foreach (var building in catalog.TownBuildings.Where(b => b.Value != BuiltInBuildings.Grail).OrderBy(b => b.Value, StringComparer.Ordinal))
        {
            var key = building.Value;
            var name = catalog.Get(building, 1).Name;
            grid.AddChild(new Label { Text = name, CustomMinimumSize = UiSizes.Width(120), ClipText = true, TooltipText = name });
            var spin = new SpinBox { MinValue = 0, MaxValue = catalog.MaxLevel(building), Value = z.StartBuildings?.GetValueOrDefault(key) ?? 0 };
            spin.ValueChanged += v =>
            {
                if (form.Rebuilding)
                {
                    return;
                }

                Zone(id, x =>
                {
                    var buildings = (x.StartBuildings ?? new Dictionary<string, int>()).ToDictionary(p => p.Key, p => p.Value);
                    if (v < 1)
                    {
                        buildings.Remove(key);
                    }
                    else
                    {
                        buildings[key] = (int)v;
                    }

                    return x with { StartBuildings = buildings.Count == 0 ? null : buildings };
                });
            };
            grid.AddChild(spin);
        }
    }

    /// <summary>A start zone's dwellings by tier (ADR-030); without tier 1 the player picks one.</summary>
    private void ShowStartDwellings(string id, TemplateZone z)
    {
        form.Heading(Texts.Line("template.zone.start-dwellings"));
        var tiers = new HBoxContainer();
        form.Box.AddChild(tiers);
        for (var tier = 1; tier <= 5; tier++)
        {
            var at = tier;
            tiers.AddChild(new Label { Text = Texts.Line("common.tier-short", ("tier", at)) });
            var spin = new SpinBox { MinValue = 0, MaxValue = at == 5 ? 1
                : 2, Value = z.StartDwellings?.Count(t => t == at) ?? 0, TooltipText = Texts.Line("template.zone.start-dwellings-tip", ("tier", at)) };
            spin.ValueChanged += v =>
            {
                if (form.Rebuilding)
                {
                    return;
                }

                Zone(id, x =>
                {
                    var dwellings = (x.StartDwellings ?? []).Where(t => t != at).Concat(Enumerable.Repeat(at, (int)v)).Order().ToList();
                    return x with { StartDwellings = dwellings.Count == 0 ? null : dwellings };
                });
            };
            tiers.AddChild(spin);
        }
    }

    /// <summary>Apply preset; with the user's presets kept, Save as preset and Delete preset.</summary>
    private void ShowPresets(string id)
    {
        form.Heading(Texts.Line("template.zone.presets"));
        var row = new HBoxContainer();
        form.Box.AddChild(row);
        row.AddChild(presets.Menu(Texts.Line("template.zone.apply-preset"), Texts.Line("template.zone.apply-preset-tip"), p => presets.Apply(id, p),
            userOnly: false));
        if (presets.KeepsUserPresets)
        {
            Button(row, Texts.Line("template.zone.save-preset"), () => presets.SaveAs(id));
            row.AddChild(presets.Menu(Texts.Line("template.zone.delete-preset"), Texts.Line("template.zone.delete-preset-tip"), presets.Delete, userOnly: true));
        }
    }

    /// <summary>The first player slot no start zone has.</summary>
    private int FreeSlot()
    {
        var used = session.Template.Zones.Select(z => z.Owner).OfType<int>().ToHashSet();
        return Enumerable.Range(0, 8).FirstOrDefault(s => !used.Contains(s));
    }
}
