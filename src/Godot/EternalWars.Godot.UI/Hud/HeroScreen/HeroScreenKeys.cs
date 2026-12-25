using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>What a key does on the hero screen (the plan's hotkeys, ADR-407).</summary>
public enum HeroKey
{
    Back,
    Close,
    PreviousHero,
    NextHero,
    NextTab,

    /// <summary>The focused stack's or artifact's actions as a list (ADR-460): the Menu key, the controller's X.</summary>
    ActionMenu,
}

/// <summary>
/// The hero screen's keys (ADR-407): Escape drops what is picked, else closes; H closes (it opened the screen); [ and ] step through the
/// player's heroes; Ctrl + Tab toggles the spell book; the Menu key (the controller's X) lists the focused stack's or
/// artifact's actions (ADR-460). Delete (dismissing the picked stack) is the action strip's, and
/// the arrows, Tab and Enter are the focus order's. The controller has B for Escape and the shoulder buttons for [ and ]. They are input
/// actions the game app adds to its input map (<see cref="AddToInputMap"/>), so they can be rebound later; each button that has a key shows
/// it on the status bar (<see cref="Hint"/>, ADR-204). A screen in an app without the actions falls back to the default keys.
/// </summary>
public static class HeroScreenKeys
{
    /// <summary>Each key's action, default key (with Ctrl or not) and label.</summary>
    public static readonly IReadOnlyDictionary<HeroKey, (string Action, Key Key, bool Ctrl, string Label)> All =
        new Dictionary<HeroKey, (string, Key, bool, string)>
        {
            [HeroKey.Back] = ("hero_back", Key.Escape, false, Texts.Key("common.back")),
            [HeroKey.Close] = ("hero_close", Key.H, false, Texts.Key("common.close")),
            [HeroKey.PreviousHero] = ("hero_previous", Key.Bracketleft, false, Texts.Key("hero.keys.previous-hero")),
            [HeroKey.NextHero] = ("hero_next", Key.Bracketright, false, Texts.Key("hero.keys.next-hero")),
            [HeroKey.NextTab] = ("hero_next_tab", Key.Tab, true, Texts.Key("hero.keys.spell-book")),
            [HeroKey.ActionMenu] = ("hero_action_menu", Key.Menu, false, Texts.Key("hero.keys.actions")),
        };

    /// <summary>The controller's button for a key, where it has one (ADR-304).</summary>
    private static JoyButton? JoyOf(HeroKey key) => key switch
    {
        HeroKey.Back => JoyButton.B,
        HeroKey.PreviousHero => JoyButton.LeftShoulder,
        HeroKey.NextHero => JoyButton.RightShoulder,
        HeroKey.ActionMenu => JoyButton.X,
        _ => null,
    };

    /// <summary>Adds the actions with their default keys to the app's input map (the game app, at start); an action already there stays.</summary>
    public static void AddToInputMap()
    {
        foreach (var (hero, (action, key, ctrl, _)) in All)
        {
            if (InputMap.HasAction(action))
            {
                continue;
            }

            InputMap.AddAction(action);
            InputMap.ActionAddEvent(action, new InputEventKey { Keycode = key, CtrlPressed = ctrl });
            if (JoyOf(hero) is { } button)
            {
                InputMap.ActionAddEvent(action, new InputEventJoypadButton { ButtonIndex = button });
            }
        }
    }

    /// <summary>The label with its key, as the status bar shows it: "Previous hero ([)".</summary>
    public static string Hint(HeroKey key) => $"{Texts.Line(All[key].Label)} ({KeyName(key)})";

    /// <summary>Whether <paramref name="event"/> presses <paramref name="key"/>: its action, or its default key without the action.</summary>
    public static bool Pressed(InputEvent @event, HeroKey key)
    {
        var (action, defaultKey, ctrl, _) = All[key];
        if (InputMap.HasAction(action))
        {
            return @event.IsActionPressed(action, exactMatch: true) && @event is not InputEventKey { Echo: true };
        }

        if (@event is InputEventJoypadButton { Pressed: true } joy)
        {
            return JoyOf(key) == joy.ButtonIndex;
        }

        return @event is InputEventKey { Pressed: true, Echo: false, AltPressed: false, ShiftPressed: false } k && k.Keycode == defaultKey && k.CtrlPressed == ctrl;
    }

    private static string KeyName(HeroKey key)
    {
        var (_, defaultKey, ctrl, _) = All[key];
        var name = defaultKey switch
        {
            Key.Bracketleft => "[",
            Key.Bracketright => "]",
            _ => OS.GetKeycodeString(defaultKey),
        };
        return ctrl ? $"Ctrl+{name}" : name;
    }
}
