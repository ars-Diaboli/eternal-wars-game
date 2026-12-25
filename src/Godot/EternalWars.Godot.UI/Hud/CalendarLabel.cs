using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Turns;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The calendar on the adventure map's status bar, right of the resources (ADR-225): the date short ("Month 1, Week 2, Day 3" as
/// <c>M1 W2 D3</c>), the date in full and the week's event (ADR-073) in its hover text, which the status line shows. In a tournament the
/// countdown follows the date: "M1 W2 D3 · Battle in 5 days", and "Last day before the battle" on its last day (ADR-366).
/// </summary>
public partial class CalendarLabel : Label
{
    public CalendarLabel()
    {
        Name = "Calendar";
        VerticalAlignment = VerticalAlignment.Center;
        MouseFilter = MouseFilterEnum.Pass;
    }

    public void Bind(GameSession session)
    {
        Refresh(session);
        new RefreshScheduler(this, () => Refresh(session)) // once a frame however many commands ran (ADR-546)
            .On<TurnStarted>(session.Events)
            .On<DayStarted>(session.Events) // an arena's day 2 starts no turn (ADR-097)
            .On<SimultaneousDayStarted>(session.Events)
            .On<CommandExecuted>(session.Events)
            .OnLanguage();
    }

    /// <summary>"Month 1, Week 2, Day 3: week of the Griffin" (or without the event in an ordinary week), with a tournament's countdown after it.</summary>
    public static string Describe(GameState state)
    {
        var week = state.WeekEvent.Kind switch
        {
            WeekEventKind.WeekOfCreature or WeekEventKind.MonthOfCreature when state.WeekEvent.Creature is { } shown && state.Creatures.TryGet(shown, out var creature) =>
                Texts.Line(state.WeekEvent.IsMonthly ? Texts.Key("hud.calendar-label.month-of")
                    : Texts.Key("hud.calendar-label.week-of"), ("creature", creature.Name)),
            WeekEventKind.Plague => Texts.Line("hud.calendar-label.plague"),
            WeekEventKind.Starvation => Texts.Line("hud.calendar-label.starvation"),
            _ => null,
        };
        var date = week is null ? Texts.Date(state.Date) : $"{Texts.Date(state.Date)}: {week}";
        return TournamentRules.Countdown(state) is { } countdown ? $"{date}. {countdown}." : date;
    }

    private void Refresh(GameSession session)
    {
        var date = session.State.Date;
        Text = Texts.Line("date.short", ("month", date.Month), ("week", date.Week), ("day", date.Day)) + (TournamentRules.Countdown(session.State) is { } countdown ? $" · {countdown}" : "");
        TooltipText = Describe(session.State);
    }
}
