using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.UI.Hud.ExchangeScreen;

/// <summary>What a key does on the exchange screen (the plan's hotkeys, ADR-407).</summary>
public enum ExchangeKey
{
    Back,
    SwapArmies,
    SwapWorn,
    GiveArmyRight,
    GiveArmyLeft,
    GiveArtifactsRight,
    GiveArtifactsLeft,
    GiveAllRight,
    GiveAllLeft,
    Revert,
}

/// <summary>
/// The exchange screen's keys (ADR-407): Escape drops what is picked, else ends the exchange; Space swaps the armies and Ctrl + Space the worn sets;
/// → and ← give from one hero to the other, the whole army with Alt, every artifact with Shift and everything (army, war machines, artifacts) with
/// Ctrl; Ctrl + Z reverts the exchange (HXS-5). Delete dismisses nothing here (the exchange's open question refuses it, and the status line says so), and Tab, the plain arrows and Enter are the focus order's. The controller has
/// B for Escape and the shoulder buttons to give everything left and right. They are input actions the game app adds to its input map
/// (<see cref="AddToInputMap"/>), so they can be rebound later; each transfer button shows its key on the status bar (<see cref="Hint"/>, ADR-204). A
/// screen in an app without the actions falls back to the default keys.
/// </summary>
public static class ExchangeScreenKeys
{
    /// <summary>Each key's action, default key with its modifiers, and label.</summary>
    public static readonly IReadOnlyDictionary<ExchangeKey, (string Action, Key Key, KeyModifierMask Modifiers, string Label)> All =
        new Dictionary<ExchangeKey, (string, Key, KeyModifierMask, string)>
        {
            [ExchangeKey.Back] = ("exchange_back", Key.Escape, 0, Texts.Key("common.back")),
            [ExchangeKey.SwapArmies] = ("exchange_swap_armies", Key.Space, 0, Texts.Key("exchange.keys.swap-armies")),
            [ExchangeKey.SwapWorn] = ("exchange_swap_worn", Key.Space, KeyModifierMask.MaskCtrl, Texts.Key("exchange.keys.swap-worn-artifacts")),
            [ExchangeKey.GiveArmyRight] = ("exchange_army_right", Key.Right, KeyModifierMask.MaskAlt, Texts.Key("exchange.keys.give-whole-army-right")),
            [ExchangeKey.GiveArmyLeft] = ("exchange_army_left", Key.Left, KeyModifierMask.MaskAlt, Texts.Key("exchange.keys.give-whole-army-left")),
            [ExchangeKey.GiveArtifactsRight] = ("exchange_artifacts_right", Key.Right, KeyModifierMask.MaskShift,
                Texts.Key("exchange.keys.give-every-artifact-right")),
            [ExchangeKey.GiveArtifactsLeft] = ("exchange_artifacts_left", Key.Left, KeyModifierMask.MaskShift, Texts.Key("exchange.keys.give-every-artifact-left")),
            [ExchangeKey.GiveAllRight] = ("exchange_all_right", Key.Right, KeyModifierMask.MaskCtrl, Texts.Key("exchange.keys.give-everything-right")),
            [ExchangeKey.GiveAllLeft] = ("exchange_all_left", Key.Left, KeyModifierMask.MaskCtrl, Texts.Key("exchange.keys.give-everything-left")),
            [ExchangeKey.Revert] = ("exchange_revert", Key.Z, KeyModifierMask.MaskCtrl, Texts.Key("exchange.undo-all")),
        };

    /// <summary>The controller's button for a key, where it has one (ADR-304).</summary>
    private static JoyButton? JoyOf(ExchangeKey key) => key switch
    {
        ExchangeKey.Back => JoyButton.B,
        ExchangeKey.GiveAllLeft => JoyButton.LeftShoulder,
        ExchangeKey.GiveAllRight => JoyButton.RightShoulder,
        _ => null,
    };

    /// <summary>Adds the actions with their default keys to the app's input map (the game app, at start); an action already there stays.</summary>
    public static void AddToInputMap()
    {
        foreach (var (exchange, (action, key, modifiers, _)) in All)
        {
            if (InputMap.HasAction(action))
            {
                continue;
            }

            InputMap.AddAction(action);
            InputMap.ActionAddEvent(action, Event(key, modifiers));
            if (JoyOf(exchange) is { } button)
            {
                InputMap.ActionAddEvent(action, new InputEventJoypadButton { ButtonIndex = button });
            }
        }
    }

    /// <summary>The label with its key, as the status bar shows it: "Give the whole army right (Alt+→)".</summary>
    public static string Hint(ExchangeKey key) => $"{Texts.Line(All[key].Label)} ({KeyName(key)})";

    /// <summary>The key alone: "Alt+→".</summary>
    public static string KeyName(ExchangeKey key)
    {
        var (_, defaultKey, modifiers, _) = All[key];
        var name = defaultKey switch
        {
            Key.Right => "→",
            Key.Left => "←",
            _ => OS.GetKeycodeString(defaultKey),
        };
        return (modifiers.HasFlag(KeyModifierMask.MaskCtrl) ? "Ctrl+" : "") + (modifiers.HasFlag(KeyModifierMask.MaskShift) ? "Shift+" : "")
            + (modifiers.HasFlag(KeyModifierMask.MaskAlt) ? "Alt+" : "") + name;
    }

    /// <summary>
    /// Whether <paramref name="event"/> presses <paramref name="key"/>: its action with exactly its modifiers, or its default key without the
    /// action.
    /// </summary>
    public static bool Pressed(InputEvent @event, ExchangeKey key)
    {
        var (action, defaultKey, modifiers, _) = All[key];
        if (InputMap.HasAction(action))
        {
            return @event.IsActionPressed(action, exactMatch: true) && @event is not InputEventKey { Echo: true };
        }

        if (@event is InputEventJoypadButton { Pressed: true } joy)
        {
            return JoyOf(key) == joy.ButtonIndex;
        }

        return @event is InputEventKey { Pressed: true, Echo: false } k && k.Keycode == defaultKey && k.CtrlPressed == modifiers.HasFlag(KeyModifierMask.MaskCtrl)
            && k.ShiftPressed == modifiers.HasFlag(KeyModifierMask.MaskShift) && k.AltPressed == modifiers.HasFlag(KeyModifierMask.MaskAlt);
    }

    private static InputEventKey Event(Key key, KeyModifierMask modifiers) => new()
    {
        Keycode = key,
        CtrlPressed = modifiers.HasFlag(KeyModifierMask.MaskCtrl),
        ShiftPressed = modifiers.HasFlag(KeyModifierMask.MaskShift),
        AltPressed = modifiers.HasFlag(KeyModifierMask.MaskAlt),
    };
}
