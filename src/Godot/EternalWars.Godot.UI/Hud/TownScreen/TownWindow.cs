namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>The town screen's windows (ADR-294, ADR-296): one per hotkey, then those opened from a building or the bottom bar.</summary>
public enum TownWindow
{
    Hall,
    Recruitment,
    Guild,
    Tavern,
    Marketplace,
    Blacksmith,
    Fort,
    Caravan,

    /// <summary>One dwelling: its large card and recruit dialog, and the upgrade (a dwelling of the building strip).</summary>
    Dwelling,

    /// <summary>The governor list (the town's portrait).</summary>
    Governor,

    /// <summary>The Undead Transformer.</summary>
    Transformer,
}
