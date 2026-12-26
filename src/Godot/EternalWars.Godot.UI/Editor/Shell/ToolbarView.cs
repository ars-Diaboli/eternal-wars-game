using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Editor.Shell;

/// <summary>
/// A row of icon buttons built from the <see cref="CommandRegistry"/>: a command's icon, or its placeholder
/// (<see cref="PlaceholderIcons"/>). The tooltip names the
/// command and its shortcut; a button whose command cannot run now is disabled and says why instead. A command that is on or off stays
/// pressed while it is on.
/// </summary>
public partial class ToolbarView : HBoxContainer
{
    private readonly List<(Button Button, EditorCommand Command)> _buttons = [];
    private CommandRegistry _commands = null!;

    /// <summary>Builds the buttons of <paramref name="items"/> (command ids; null: a separator).</summary>
    public void Bind(CommandRegistry commands, IReadOnlyList<string?> items)
    {
        _commands = commands;
        foreach (var id in items)
        {
            if (id is null)
            {
                AddChild(new VSeparator());
                continue;
            }

            var command = commands[id];
            var button = new Button { Text = command.Name, ToggleMode = command.IsOn is not null };
            button.WithIcon(PlaceholderIcons.Of(command, PlaceholderIcons.ToolbarSize), PlaceholderIcons.ToolbarSize);

            button.Pressed += () => commands.Run(id);
            AddChild(button);
            _buttons.Add((button, command));
        }

        this.WhileInTree(() => commands.StateChanged += Refresh, () => commands.StateChanged -= Refresh);
        Refresh();
    }

    private void Refresh()
    {
        foreach (var (button, command) in _buttons)
        {
            var whyNot = command.WhyNot?.Invoke();
            button.Disabled = whyNot is not null;
            button.TooltipText = whyNot is null ? command.Label : Texts.Labelled(command.Label, whyNot);
            if (command.IsOn is { } isOn)
            {
                button.SetPressedNoSignal(isOn());
            }
        }
    }
}
