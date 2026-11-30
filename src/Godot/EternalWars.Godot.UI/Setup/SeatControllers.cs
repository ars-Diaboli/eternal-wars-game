using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>
/// The "Controlled by" choice of a player on the new-game screen: Human or Computer, or in a LAN host's lobby (ADR-194) Here, LAN player or
/// Computer. The item ids say how the colour is played.
/// </summary>
internal static class SeatControllers
{
    public const int Computer = 0;
    public const int Here = 1;
    public const int Remote = 2;

    /// <summary>Here, LAN player or Computer; a start for computer players only offers Computer.</summary>
    public static OptionButton Lan(int selected, bool humanAllowed)
    {
        var controller = new OptionButton
        {
            TooltipText = "Here: played on this computer. LAN player: a player who joins from another computer. Computer: the computer plays it.",
        };
        controller.AddItem("Here", Here);
        controller.AddItem("LAN player", Remote);
        controller.AddItem("Computer", Computer);
        controller.SetItemDisabled(0, !humanAllowed);
        controller.SetItemDisabled(1, !humanAllowed);
        controller.Select(controller.GetItemIndex(humanAllowed ? selected : Computer));
        return controller;
    }

    /// <summary>Human or Computer; a start for computer players only offers Computer.</summary>
    public static OptionButton HumanOrComputer(bool human, bool humanAllowed)
    {
        var controller = new OptionButton();
        controller.AddItem("Human", Here);
        controller.AddItem("Computer", Computer);
        controller.SetItemDisabled(0, !humanAllowed);
        controller.Select(human && humanAllowed ? 0 : 1);
        return controller;
    }

    public static LanSeatKind KindOf(OptionButton controller) => controller.GetSelectedId() switch
    {
        Remote => LanSeatKind.Remote,
        Computer => LanSeatKind.Computer,
        _ => LanSeatKind.Here,
    };
}
