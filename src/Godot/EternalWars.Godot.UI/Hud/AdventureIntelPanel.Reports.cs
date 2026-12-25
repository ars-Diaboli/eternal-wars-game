using System.Globalization;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Turns;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Hud;

public partial class AdventureIntelPanel
{
    private const int FactColumns = 3;
    private sealed record IntelFact(string Name, ReportTableCell Unit, ReportTableCell Value, string? Subject);

    private static IReadOnlyList<ReportTableColumn> IntelColumns =>
    [
        new(Texts.Key("report.column.name"), 205),
        new(Texts.Key("report.column.unit"), 130),
        new(Texts.Key("report.column.value"), 280, ReportTableSortKind.Automatic),
        new(Texts.Key("report.column.source"), 155),
        new(Texts.Key("report.column.last-seen"), 185, ReportTableSortKind.Number),
    ];

    private void ShowArmies(ArmiesSighted report)
    {
        var title = Texts.Line("intel.title.vision", ("x", report.Center.X), ("y", report.Center.Y), ("radius", report.Radius));
        var rows = new List<IntelFact>();
        foreach (var army in report.Armies)
        {
            AddArmy(rows, _session.State, army);
        }

        ShowReport(title, "intel.source.vision", rows, Total("intel.total.armies", "report.unit.armies", report.Armies.Count));
    }

    private void ShowDetected(MagicDetected report)
    {
        var title = Texts.Line("intel.title.detect-magic", ("x", report.Center.X), ("y", report.Center.Y), ("radius", report.Radius));
        var rows = report.Objects.SelectMany(item => item.Contents.Select(content =>
            Fact(item.Name, Texts.Line("report.unit.at", ("x", item.Position.X), ("y", item.Position.Y)), content,
                jump: JumpTo(item.Position)))).ToList();
        ShowReport(title, "intel.source.detect-magic", rows, Total("intel.total.objects", "report.unit.objects", report.Objects.Count));
    }

    private void ShowGraves(GravesMarked report)
    {
        var hero = _session.State.GetHero(report.Hero);
        var rows = new List<IntelFact>
        {
            Fact(Texts.Key("intel.necromancy-bonus"), Texts.Key("report.unit.percent"), $"+{report.Percent} %", report.Percent),
        };
        foreach (var army in report.Guards)
        {
            AddArmy(rows, _session.State, army);
        }

        ShowReport(Texts.Line("intel.title.grave-whisper", ("hero", hero.Name)), "intel.source.grave-whisper", rows,
            Total("intel.total.guards", "report.unit.armies", report.Guards.Count));
    }

    private void ShowLedgerReport(LedgerReport report)
    {
        var state = _session.State;
        var next = report.NextWeek.Kind == WeekEventKind.None ? Texts.Key("intel.week.ordinary") : report.NextWeek.Describe(state.Creatures);
        var rows = new List<IntelFact> { Fact(Texts.Key("intel.next-week"), Texts.Key("report.unit.event"), next) };
        foreach (var army in report.Heroes)
        {
            AddArmy(rows, state, army);
        }

        ShowReport(Texts.Key("intel.title.ledger"), "intel.source.ledger", rows, Total("intel.total.heroes", "report.unit.heroes", report.Heroes.Count));
    }

    private void ShowTownReport(TownIntel town, string? title)
    {
        var state = _session.State;
        var owner = town.Owner is { } id ? state.GetPlayer(id).Name : Texts.Line("report.neutral");
        var caption = title ?? Texts.Line("intel.source.eavesdrop");
        var rows = new List<IntelFact>
        {
            Fact(town.Name, Texts.Key("report.unit.town"), Texts.Line("intel.town.identity", ("type", town.TownType), ("owner", owner)),
                jump: JumpTo(state.Memory.Get(state.CurrentPlayer.Id, town.Town)?.VisitPosition)),
        };

        AddBuildings(rows, town.Buildings);
        AddStacks(rows, Texts.Key("intel.available"), town.Available);
        AddStacks(rows, Texts.Key("intel.garrison"), town.Garrison);
        if (town.GarrisonHero is { } inside)
        {
            AddArmy(rows, state, inside);
        }

        if (town.VisitingHero is { } visitor)
        {
            AddArmy(rows, state, visitor);
        }

        var source = title is null ? "intel.source.eavesdrop" : "intel.source.scouting";
        ShowReport(Texts.Line("intel.title.town", ("source", caption), ("town", town.Name)), source, rows,
            Total("intel.total.towns", "report.unit.towns", 1), lastSeenKnown: title is null);
    }

    private void AddBuildings(List<IntelFact> rows, IReadOnlyList<string>? buildings)
    {
        if (buildings is null)
        {
            rows.Add(Fact(Texts.Key("intel.buildings"), Texts.Key("report.unit.buildings"), Texts.Key("report.unknown"), unknown: true));
            return;
        }

        rows.Add(Fact(Texts.Key("intel.buildings"), Texts.Key("report.unit.buildings"),
            buildings.Count == 0 ? Texts.Key("report.none") : Texts.Line("report.count", ("count", buildings.Count)), buildings.Count));
        rows.AddRange(buildings.Select(building => Fact(building, Texts.Key("report.unit.building"), Texts.Key("report.known"))));
    }

    private void AddStacks(List<IntelFact> rows, string group, IReadOnlyList<ShownStack>? stacks)
    {
        if (stacks is null)
        {
            rows.Add(Fact(group, Texts.Key("report.unit.creatures"), Texts.Key("report.unknown"), unknown: true));
            return;
        }

        var total = StackTotal(stacks);
        rows.Add(Fact(group, Texts.Key("report.unit.creatures"), total.Text, total.SortNumber));
        rows.AddRange(stacks.Select(stack => StackFact(stack, Tr(group))));
    }

    private void AddArmy(List<IntelFact> rows, GameState state, ShownArmy army)
    {
        var name = army.Owner is { } owner
            ? Texts.Line("intel.army.owner", ("army", army.Name), ("owner", state.GetPlayer(owner).Name))
            : army.Name;
        var location = Texts.Line("report.unit.at", ("x", army.Position.X), ("y", army.Position.Y));
        var total = StackTotal(army.Stacks);
        rows.Add(Fact(name, location, total.Text, total.SortNumber, jump: JumpTo(army.Position)));
        rows.AddRange(army.Stacks.Select(stack => StackFact(stack, army.Name)));

        if (army.Hero is not null)
        {
            var artifacts = army.ArtifactsHidden
                ? Texts.Key("report.hidden")
                : army.Artifacts.Count == 0
                    ? Texts.Key("report.none")
                    : string.Join(", ", army.Artifacts.Select(id => state.Artifacts.TryGet(id, out var item) ? item.Name : id.Value));
            rows.Add(Fact(Texts.Key("intel.artifacts"), Texts.Key("report.unit.artifacts"), artifacts, textSort: artifacts, subject: army.Name));
        }

        if (army.Details is { } details)
        {
            rows.Add(Fact(Texts.Key("intel.hero-details"), Texts.Key("report.unit.stats"),
                Texts.Line("intel.hero-stats", ("level", details.Level), ("attack", details.Attack), ("defense", details.Defense),
                    ("spellPower", details.SpellPower), ("knowledge", details.Knowledge)), details.Level, subject: army.Name));
            if (details.WarMachines is { } machines)
            {
                rows.Add(Fact(Texts.Key("intel.war-machines"), Texts.Key("report.unit.machines"),
                    machines.Count == 0 ? Texts.Key("report.none") : string.Join(", ", machines.Select(m => m.Name())), machines.Count, subject: army.Name));
            }

            if (details.Skills is { } skills)
            {
                var listed = skills.Count == 0 ? Texts.Key("report.none") : string.Join(", ", skills.OrderBy(skill => skill.Key)
                    .Select(skill => $"{(BuiltInSkills.Contains(skill.Key) ? BuiltInSkills.Get(skill.Key).Name : skill.Key.Value)} ({skill.Value.Name()})"));
                rows.Add(Fact(Texts.Key("intel.skills"), Texts.Key("report.unit.skills"), listed, skills.Count, subject: army.Name));
            }

            if (details.Spells is { } spells)
            {
                var listed = spells.Count == 0 ? Texts.Key("report.none") : string.Join(", ", spells.Select(id => state.Spells.TryGet(id, out var spell) ? spell.Name : id.Value));
                rows.Add(Fact(Texts.Key("intel.spells"), Texts.Key("report.unit.spells"), listed, spells.Count, subject: army.Name));
            }
        }

        if (army.Veiled)
        {
            rows.Add(Fact(Texts.Key("intel.veiled"), Texts.Key("report.unit.status"), Texts.Key("report.sizes-only"), subject: army.Name));
        }
    }

    private IntelFact StackFact(ShownStack stack, string subject)
    {
        var creature = _session.State.Creatures.TryGet(stack.Creature, out var definition) ? definition.Name : stack.Creature.Value;
        var count = stack.Count is { } exact ? exact.ToString("N0", CultureInfo.InvariantCulture) : stack.Amount;
        return Fact(creature, Texts.Key("report.unit.creatures"), count, stack.Count ?? stack.Min, subject: subject);
    }

    private void ShowReport(
        string title,
        string sourceKey,
        IReadOnlyList<IntelFact> reportRows,
        IntelFact total,
        bool lastSeenKnown = true)
    {
        var source = Texts.Key(sourceKey);
        var day = _session.State.Date;
        var lastSeen = lastSeenKnown ? Texts.Line("report.day", ("date", day)) : Texts.Key("report.unknown");
        var absoluteDay = lastSeenKnown ? day.AbsoluteDay : (long?)null;
        // Qualify repeated facts with the subject in this snapshot. Never look up a hero or a stack in the live world.
        var repeated = reportRows.GroupBy(row => row.Name).Where(group => group.Select(row => row.Subject).Distinct().Skip(1).Any())
            .Select(group => group.Key).ToHashSet();
        ReportTableRow WithMetadata(IntelFact row)
        {
            var name = repeated.Contains(row.Name) && !string.IsNullOrEmpty(row.Subject)
                ? Texts.Line("intel.subject", ("fact", Tr(row.Name)), ("subject", row.Subject)) : row.Name;
            return new ReportTableRow(
            [
                new ReportTableCell(name, TextSort: name),
                row.Unit,
                row.Value,
                new ReportTableCell(source, TextSort: source),
                new ReportTableCell(lastSeen, Number: absoluteDay, Unknown: !lastSeenKnown),
            ]);
        }

        // Every row, including the total, receives the same source and date above, and a dated report's title names that source.
        // So it leaves both columns out until they are asked for. Undated scouting keeps them. The shown words never decide this:
        // another language may name the source differently inside the title.
        _title.Text = title;
        _date.Text = lastSeen;
        _date.Visible = _columns.Visible = lastSeenKnown;
        _columns.AddThemeColorOverride(UiTheme.SelectionColor, Palette.ForPlayer(_session.State, _session.State.CurrentPlayer.Id));
        _columns.SetPressedNoSignal(false);
        _table.Display(IntelColumns, reportRows.Select(WithMetadata).ToList(), [WithMetadata(total) with { Pinned = true }],
            visibleColumns: lastSeenKnown ? FactColumns : null);
        Visible = true;
    }

    private static IntelFact Fact(
        string name,
        string unit,
        string value,
        long? number = null,
        string? textSort = null,
        bool unknown = false,
        string? subject = null,
        Action? jump = null) =>
        new(name, new ReportTableCell(unit, TextSort: unit, Jump: jump), new ReportTableCell(value, number, textSort, unknown), subject);

    private static IntelFact Total(string nameKey, string unitKey, int count) =>
        Fact(Texts.Key(nameKey), Texts.Key(unitKey), count.ToString("N0", CultureInfo.InvariantCulture), count);

    private static (string Text, long? SortNumber) StackTotal(IReadOnlyList<ShownStack> stacks)
    {
        if (stacks.Count == 0)
        {
            return ("0", 0);
        }

        var minimum = stacks.Sum(stack => (long)stack.Min);
        if (stacks.All(stack => stack.Count is not null))
        {
            var exact = stacks.Sum(stack => (long)stack.Count!.Value);
            return (exact.ToString("N0", CultureInfo.InvariantCulture), exact);
        }

        long? maximum = stacks.Any(stack => stack.Max is null) ? null : stacks.Sum(stack => (long)stack.Max!.Value);
        var range = maximum is { } max
            ? $"{minimum.ToString("N0", CultureInfo.InvariantCulture)}–{max.ToString("N0", CultureInfo.InvariantCulture)}"
            : $"{minimum.ToString("N0", CultureInfo.InvariantCulture)}+";
        return (range, minimum);
    }
}
