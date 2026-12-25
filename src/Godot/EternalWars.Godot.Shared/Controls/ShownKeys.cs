using System.Text.RegularExpressions;
using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.Shared.Controls;

/// <summary>
/// What no screen may show (ADR-756): a key of the text tables in place of its line, or an argument nobody filled (<c>{hero}</c>). The engine
/// translates a text that is a key and nothing else, so a key joined with other text reaches the player as it is. A smoke run looks at every
/// visible control, menu and 3D label every <see cref="Interval"/> frames; each key or argument found is an error once, which fails the scenario.
/// </summary>
internal sealed partial class ShownKeys
{
    /// <summary>The frames from one look to the next.</summary>
    private const int Interval = 5;

    private readonly HashSet<string> _told = [];

    /// <summary>Looks at what is visible under <paramref name="root"/>, when <paramref name="frame"/> of the script is one to look at.</summary>
    public void Look(Node root, int frame)
    {
        if (frame % Interval != 0)
        {
            return;
        }

        foreach (var node in Under(root, nameof(Control)))
        {
            if (node is Control control && control.IsVisibleInTree())
            {
                Tell(control, TextsOf(control), frame);
            }
        }

        foreach (var node in Under(root, nameof(PopupMenu)))
        {
            // A closed menu too, while what opens it is visible: its items read the same once it opens.
            if (node is PopupMenu menu && (menu.Visible || menu.GetParent() is Control { } owner && owner.IsVisibleInTree()))
            {
                Tell(menu, Enumerable.Range(0, menu.ItemCount).SelectMany(i => new[] { menu.GetItemText(i), menu.GetItemTooltip(i) }), frame);
            }
        }

        foreach (var node in Under(root, nameof(Label3D)))
        {
            if (node is Label3D caption && caption.IsVisibleInTree())
            {
                Tell(caption, [caption.Text], frame);
            }
        }
    }

    private static IEnumerable<Node> Under(Node root, string type) => root.FindChildren("*", type, recursive: true, owned: false);

    /// <summary>The texts a control shows or gives to the status bar, as they were set; what a person typed is not one of them.</summary>
    private static IEnumerable<string> TextsOf(Control control)
    {
        var own = control switch
        {
            Label label => [label.Text],
            Button button => [button.Text],
            RichTextLabel rich => [rich.GetParsedText()],
            LineEdit { Text: var text } line => line.GetParent() is SpinBox ? [line.PlaceholderText, text] : [line.PlaceholderText], // a number with its words
            TextEdit edit => [edit.PlaceholderText],
            TabBar tabs => Enumerable.Range(0, tabs.TabCount).SelectMany(i => new[] { tabs.GetTabTitle(i), tabs.GetTabTooltip(i) }),
            ItemList list => Enumerable.Range(0, list.ItemCount).SelectMany(i => new[] { list.GetItemText(i), list.GetItemTooltip(i) }),
            Tree tree => Enumerable.Range(0, tree.Columns).Select(tree.GetColumnTitle).Concat(RowsOf(tree.GetRoot(), tree.Columns)),
            _ => Enumerable.Empty<string>(),
        };
        var labels = control.GetMetaList().Select(name => control.GetMeta(name)).Where(m => m.VariantType == Variant.Type.String).Select(m => m.AsString());
        return own.Append(control.TooltipText).Concat(labels);
    }

    private static IEnumerable<string> RowsOf(TreeItem? item, int columns)
    {
        for (var row = item; row is not null; row = row.GetNextVisible())
        {
            for (var column = 0; column < columns; column++)
            {
                yield return row.GetText(column);
                yield return row.GetTooltipText(column);
            }
        }
    }

    private void Tell(Node node, IEnumerable<string> texts, int frame)
    {
        foreach (var text in texts.Where(t => t.Length > 0))
        {
            var shown = node.Atr(text);
            foreach (var raw in KeyOrArgument().Matches(shown).Where(m => m.Groups["argument"].Success || Texts.Catalog.Table(TextCatalog.English).Has(m.Value)))
            {
                if (_told.Add(raw.Value))
                {
                    GD.PushError($"autoinput: '{raw.Value}' is shown as it is, in '{shown.ReplaceLineEndings(" | ")}' at frame {frame} ({node.GetPath()})");
                }
            }
        }
    }

    [GeneratedRegex(@"\{(?<argument>[A-Za-z][\w-]*)\}|[a-z0-9-]+(?:\.[a-z0-9-]+)+")]
    private static partial Regex KeyOrArgument();
}
