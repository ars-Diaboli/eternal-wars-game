using System.Globalization;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Turns;
using Godot;

namespace EternalWars.Godot.UI.Hud;

public partial class AdventureIntelPanel
{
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
        var rows = new List<ReportTableRow>();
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
        var rows = new List<ReportTableRow>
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
        var rows = new List<ReportTableRow> { Fact(Texts.Key("intel.next-week"), Texts.Key("report.unit.event"), next) };
        foreach (var army in report.Heroes)
        {
            AddArmy(rows, state, army);
        }

        ShowReport(Texts.Key("intel.title.ledger"), "intel.source.ledger", rows, Total("intel.total.heroes", "report.unit.heroes", report.Heroes.Count));
    }

    private void ShowTownReport(TownIntel town, string? title)
    {
        var state = _session.State;
        var owner = town.Owner is { } id ? state.GetPlayer(id).Name : Texts.Key("report.neutral");
        var caption = title ?? Texts.Line("intel.source.eavesdrop");
        var rows = new List<ReportTableRow>
        {
            Fact(town.Name, Texts.Key("report.unit.town"), Texts.Line("intel.town.identity", ("type", town.TownType.Value), ("owner", owner)),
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

    private void AddBuildings(List<ReportTableRow> rows, IReadOnlyList<string>? buildings)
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

    private void AddStacks(List<ReportTableRow> rows, string group, IReadOnlyList<ShownStack>? stacks)
    {
        if (stacks is null)
        {
            rows.Add(Fact(group, Texts.Key("report.unit.creatures"), Texts.Key("report.unknown"), unknown: true));
            return;
        }

        var total = StackTotal(stacks);
        rows.Add(Fact(group, Texts.Key("report.unit.creatures"), total.Text, total.SortNumber));
        rows.AddRange(stacks.Select(stack => StackFact(stack)));
    }

    private void AddArmy(List<ReportTableRow> rows, GameState state, ShownArmy army)
    {
        var name = army.Owner is { } owner
            ? Texts.Line("intel.army.owner", ("army", army.Name), ("owner", state.GetPlayer(owner).Name))
            : army.Name;
        var location = Texts.Line("report.unit.at", ("x", army.Position.X), ("y", army.Position.Y));
        var total = StackTotal(army.Stacks);
        rows.Add(Fact(name, location, total.Text, total.SortNumber, jump: JumpTo(army.Position)));
        rows.AddRange(army.Stacks.Select(StackFact));

        if (army.Hero is not null)
        {
            var artifacts = army.ArtifactsHidden
                ? Texts.Key("report.hidden")
                : army.Artifacts.Count == 0
                    ? Texts.Key("report.none")
                    : string.Join(", ", army.Artifacts.Select(id => state.Artifacts.TryGet(id, out var item) ? item.Name : id.Value));
            rows.Add(Fact(Texts.Key("intel.artifacts"), Texts.Key("report.unit.artifacts"), artifacts, textSort: artifacts));
        }

        if (army.Details is { } details)
        {
            rows.Add(Fact(Texts.Key("intel.hero-details"), Texts.Key("report.unit.stats"),
                Texts.Line("intel.hero-stats", ("level", details.Level), ("attack", details.Attack), ("defense", details.Defense),
                    ("spellPower", details.SpellPower), ("knowledge", details.Knowledge)), details.Level));
            if (details.WarMachines is { } machines)
            {
                rows.Add(Fact(Texts.Key("intel.war-machines"), Texts.Key("report.unit.machines"),
                    machines.Count == 0 ? Texts.Key("report.none") : string.Join(", ", machines), machines.Count));
            }

            if (details.Skills is { } skills)
            {
                var listed = skills.Count == 0 ? Texts.Key("report.none") : string.Join(", ", skills.OrderBy(skill => skill.Key)
                    .Select(skill => $"{(BuiltInSkills.Contains(skill.Key) ? BuiltInSkills.Get(skill.Key).Name : skill.Key.Value)} ({skill.Value})"));
                rows.Add(Fact(Texts.Key("intel.skills"), Texts.Key("report.unit.skills"), listed, skills.Count));
            }

            if (details.Spells is { } spells)
            {
                var listed = spells.Count == 0 ? Texts.Key("report.none") : string.Join(", ", spells.Select(id => state.Spells.TryGet(id, out var spell) ? spell.Name : id.Value));
                rows.Add(Fact(Texts.Key("intel.spells"), Texts.Key("report.unit.spells"), listed, spells.Count));
            }
        }

        if (army.Veiled)
        {
            rows.Add(Fact(Texts.Key("intel.veiled"), Texts.Key("report.unit.status"), Texts.Key("report.sizes-only")));
        }
    }

    private ReportTableRow StackFact(ShownStack stack)
    {
        var creature = _session.State.Creatures.TryGet(stack.Creature, out var definition) ? definition.Name : stack.Creature.Value;
        var count = stack.Count is { } exact ? exact.ToString("N0", CultureInfo.InvariantCulture) : stack.Amount;
        return Fact(creature, Texts.Key("report.unit.creatures"), count, stack.Count ?? stack.Min);
    }

    private void ShowReport(
        string title,
        string sourceKey,
        IEnumerable<ReportTableRow> reportRows,
        ReportTableRow total,
        bool lastSeenKnown = true)
    {
        var source = Texts.Key(sourceKey);
        var day = _session.State.Date;
        var lastSeen = lastSeenKnown ? Texts.Line("report.day", ("date", day)) : Texts.Key("report.unknown");
        var absoluteDay = lastSeenKnown ? day.AbsoluteDay : (long?)null;
        ReportTableRow WithMetadata(ReportTableRow row) => new(
        [
            .. row.Cells,
            new ReportTableCell(source, TextSort: source),
            new ReportTableCell(lastSeen, Number: absoluteDay, Unknown: !lastSeenKnown),
        ], row.Pinned);

        _title.Text = title;
        _table.Display(IntelColumns, reportRows.Select(WithMetadata).ToList(), [WithMetadata(total with { Pinned = true })]);
        Visible = true;
    }

    private static ReportTableRow Fact(
        string name,
        string unit,
        string value,
        long? number = null,
        string? textSort = null,
        bool unknown = false,
        bool pinned = false,
        Action? jump = null) =>
        new(
        [
            new ReportTableCell(name, TextSort: name),
            new ReportTableCell(unit, TextSort: unit, Jump: jump),
            new ReportTableCell(value, number, textSort, unknown),
        ], pinned);

    private static ReportTableRow Total(string nameKey, string unitKey, int count) =>
        Fact(Texts.Key(nameKey), Texts.Key(unitKey), count.ToString("N0", CultureInfo.InvariantCulture), count, pinned: true);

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
