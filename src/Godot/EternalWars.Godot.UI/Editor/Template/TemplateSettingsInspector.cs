using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Turns;
using EternalWars.Core.Generation;
using Godot;
using static EternalWars.Godot.UI.Editor.Template.TemplateEditorControls;

namespace EternalWars.Godot.UI.Editor.Template;

/// <summary>
/// The template's own settings in the inspector, shown when nothing is selected: name, description, players and teams, tournament, hero
/// limit, underground, symmetry, the connections' guard, the fairness rules, the piles beside mines, roads, week events and the sizes it is made for. <paramref name="refresh"/> asks for
/// the inspector and the sizes to show again at the end of the frame; <paramref name="showSizes"/> refills the top row's sizes.
/// </summary>
internal sealed class TemplateSettingsInspector(TemplateInspectorForm form, TemplateEditorSession session, Action refresh, Action showSizes)
{
    public void Show()
    {
        var t = session.Template;
        form.Heading(Texts.Line("template.settings.title"));
        form.Text(Texts.Line("template.settings.name"), t.Name, v => session.UpdateTemplate(x => x with { Name = v.Trim() }));
        form.Text(Texts.Line("template.settings.description"), t.Description, v => session.UpdateTemplate(x => x with { Description = v }), multiline: true);
        form.Box.AddChild(new Label { Text = Texts.Line("template.settings.players", ("count", t.MaxPlayers)) });
        form.Spin(Texts.Line("template.settings.fewest-players"), t.MinPlayers, 2, 8,
            v => session.UpdateTemplate(x => TemplateEditorSession.SyncPlayers(x with { MinPlayers = v })));
        form.Spin(Texts.Line("template.settings.most-humans"), t.MaxHumans ?? 0, 0, 8,
            v => session.UpdateTemplate(x => x with { MaxHumans = v == 0 ? null : v }), tooltip: Texts.Line("template.settings.no-limit"));
        form.Spin(Texts.Line("template.settings.teams-from"), t.MinTeams ?? 0, 0, 8,
            v => session.UpdateTemplate(x => x with { MinTeams = v < 2 ? null : v }), tooltip: Texts.Line("template.settings.no-limit"));
        form.Spin(Texts.Line("template.settings.teams-to"), t.MaxTeams ?? 0, 0, 8,
            v => session.UpdateTemplate(x => x with { MaxTeams = v < 2 ? null : v }), tooltip: Texts.Line("template.settings.no-limit"));
        form.Check(Texts.Line("template.settings.teams-locked"), t.TeamsLocked, v => session.UpdateTemplate(x => x with { TeamsLocked = v }));
        form.Check(Texts.Line("template.settings.tournament"), t.Tournament, v =>
        {
            session.UpdateTemplate(x => TemplateEditorSession.WithTournament(x, v)); // two players build up apart, then one battle (ADR-366)
            refresh(); // the hero limit row follows
        }, Texts.Line("template.settings.tournament-tip"));
        if (!t.Tournament || t.MaxHeroes != 1) // a loaded tournament with another limit shows the row its warning names
        {
            form.Spin(Texts.Line("template.settings.hero-limit"), t.MaxHeroes, 1, 8, v => session.UpdateTemplate(x => x with { MaxHeroes = v }));
        }

        form.Check(Texts.Line("template.settings.underground"), t.Underground, v => session.UpdateTemplate(x => x with { Underground = v }));
        form.Choice(Texts.Line("template.settings.symmetry"), Enum.GetValues<TemplateSymmetry>(), t.Symmetry,
            v => session.UpdateTemplate(x => x with { Symmetry = v }), icon: SymmetryIcon);
        form.Choice(Texts.Line("template.settings.connection-guard"), Enum.GetValues<ConnectionGuard>(), t.ConnectionGuard,
            v => session.UpdateTemplate(x => x with { ConnectionGuard = v }),
            icon: g => GuardIcon(g));
        ShowFairness(t);
        form.Check(Texts.Line("template.mine-piles"), t.MinePiles, v => session.UpdateTemplate(x => x with { MinePiles = v }), Texts.Line("template.mine-piles.tip"));
        ShowRoads(t);
        ShowWeekEvents(t);
        ShowSizes(t);
    }

    /// <summary>
    /// The three fairness measures (ADR-550): enforced (an attempt fails on a gap, after the small ones are repaired, ADR-551), advisory (the gap
    /// is shown, the map kept) or off (not measured).
    /// </summary>
    private void ShowFairness(MapTemplate t)
    {
        foreach (var measure in Enum.GetValues<FairnessMeasure>())
        {
            form.Choice(Texts.Line("template.settings.fairness", ("measure", TemplateFairness.NameOf(measure))), Enum.GetValues<FairnessRule>(),
                t.Fairness.Of(measure),
                v => session.UpdateTemplate(x => x with { Fairness = x.Fairness.With(measure, v) }), RuleName);
        }
    }

    private static string RuleName(FairnessRule rule) => rule switch
    {
        FairnessRule.Enforced => Texts.Line("template.settings.rule-enforced"),
        FairnessRule.Advisory => Texts.Line("template.settings.rule-advisory"),
        _ => Texts.Line("template.settings.rule-off"),
    };

    private void ShowRoads(MapTemplate t)
    {
        form.Check(Texts.Line("template.settings.roads"), t.Roads.Enabled, v => session.UpdateTemplate(x => x with { Roads = x.Roads with { Enabled = v } }));
        form.Choice(Texts.Line("template.settings.road-type"), Enum.GetValues<RoadType>(), t.Roads.Type,
            v => session.UpdateTemplate(x => x with { Roads = x.Roads with { Type = v } }));
        form.Ticks(Texts.Line("template.settings.roads-to-mines"), Enum.GetValues<ResourceType>(), t.Roads.Mines,
            v => session.UpdateTemplate(x => x with { Roads = x.Roads with { Mines = v } }));
        form.Check(Texts.Line("template.settings.roads-to-gates"), t.Roads.Gates, v => session.UpdateTemplate(x => x with { Roads = x.Roads with { Gates = v } }));
    }

    private void ShowWeekEvents(MapTemplate t)
    {
        form.Check(Texts.Line("template.settings.week-events"), t.WeekEvents.Enabled,
            v => session.UpdateTemplate(x => x with { WeekEvents = x.WeekEvents with { Enabled = v } }));
        form.Spin(Texts.Line("template.settings.weeks-before-events"), t.WeekEvents.SkipWeeks, 0, WeekEventSettings.MaxSkipWeeks,
            v => session.UpdateTemplate(x => x with { WeekEvents = x.WeekEvents with { SkipWeeks = v } }));
        form.Ticks(Texts.Line("template.settings.weekly-factions"), WeekEventSettings.Factions, t.WeekEvents.ToSettings().Weekly,
            v => session.UpdateTemplate(x => x with { WeekEvents = x.WeekEvents with { WeeklyFactions = Factions(v) } }), Heraldry.FactionName);
        form.Ticks(Texts.Line("template.settings.monthly-factions"), WeekEventSettings.Factions, t.WeekEvents.ToSettings().Monthly,
            v => session.UpdateTemplate(x => x with { WeekEvents = x.WeekEvents with { MonthlyFactions = Factions(v) } }), Heraldry.FactionName);
    }

    /// <summary>The sizes the template is made for, a tick each; the top row's sizes follow.</summary>
    private void ShowSizes(MapTemplate t)
    {
        var sizes = form.Row(Texts.Line("template.settings.sizes"));
        var grid = new GridContainer { Columns = 4 };
        sizes.AddChild(grid);
        foreach (var size in MapSizes.Standard)
        {
            var box = new CheckBox { Text = $"{size}", ButtonPressed = t.Sizes.Contains(size) };
            box.Toggled += on =>
            {
                session.UpdateTemplate(x => x with { Sizes = on ? [.. x.Sizes.Append(size).Distinct().Order()] : [.. x.Sizes.Where(s => s != size)] });
                showSizes();
            };
            grid.AddChild(box);
        }
    }

    /// <summary>Week event factions as kept: null when they are the playable towns (the default).</summary>
    private static IReadOnlyList<string>? Factions(IReadOnlyList<string> ticked) =>
        ticked.Order(StringComparer.Ordinal).SequenceEqual(BuiltInMapObjects.PlayableTowns.Select(t => t.Value).Order(StringComparer.Ordinal)) ? null : ticked;
}
