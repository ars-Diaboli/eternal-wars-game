using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Editor;

/// <summary>
/// An undo history as a list (EDIT-1, EDIT-2, ADR-250): the state the history starts from, then every step, oldest first. The row of the
/// state the map (or the template) is in is selected and the undone steps after it are dim; a click on a row jumps there
/// (<see cref="IUndoSession.UndoTo"/>). The map's is a tab of the bottom region; the template editor shows the template's beside its issues.
/// Only a click of the left button jumps: the list takes no keys (no focus, no search by typing), so a key meant for the map or a
/// shortcut never moves the history.
/// </summary>
public partial class HistoryPanel : ItemList
{
    private IUndoSession _session = null!;
    private string _startTip = Texts.Key("editor.history.start-tip");

    /// <summary>The history of <paramref name="session"/>; <paramref name="startTip"/> is the first row's tooltip, the map's when not given.</summary>
    public void Bind(IUndoSession session, string? startTip = null)
    {
        _session = session;
        _startTip = startTip ?? _startTip;
        AllowSearch = false;
        FocusMode = FocusModeEnum.None;
        ItemClicked += (index, _, button) =>
        {
            if (button == (long)MouseButton.Left && (int)index != _session.History.Position)
            {
                _session.UndoTo((int)index);
            }
        };
        // At the end of the frame: a jump is made from this list's own signal, and the list is not rebuilt inside it.
        new RefreshScheduler(this, Refresh).OnlyWhileShown().On<UndoHistoryChanged>(session.Events);
        Refresh();
    }

    private void Refresh()
    {
        Clear();
        var history = _session.History;
        var steps = history.Steps;
        AddItem(Texts.Line("editor.history.start"));
        SetItemTooltip(0, Texts.Line(_startTip));
        for (var i = 0; i < steps.Count; i++)
        {
            var index = AddItem($"{i + 1}. {steps[i]}");
            if (i >= history.Position)
            {
                SetItemCustomFgColor(index, UiTheme.TextDone);
                SetItemTooltip(index, Texts.Line("editor.history.undone"));
            }
        }

        Select(history.Position);
        EnsureCurrentIsVisible();
    }
}
