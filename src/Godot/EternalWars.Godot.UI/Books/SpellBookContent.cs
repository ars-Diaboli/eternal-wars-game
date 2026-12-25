using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Magic;
using Godot;

namespace EternalWars.Godot.UI.Books;

/// <summary>
/// One line in a spell book's left-page list (<see cref="SpellBookView"/>): a spell at its rank, a warcry, or a week-long spell read again.
/// <see cref="Label"/> is what scripted input and the status bar name it by ("Bless II (5 mana)"); <see cref="Category"/> the tab it is under
/// (<see cref="SpellCategories"/>); <see cref="Detail"/> the small line under the name ("Level 1 · 5 mana"). <see cref="Refusal"/> explains why
/// it is unavailable and is shown on the right page; null when it can be used. <see cref="Picked"/>: what a left click does, null when it is
/// inspection-only. <see cref="Info"/>: its detailed right-page sheet. <see cref="Emblem"/> and <see cref="Glow"/>: its
/// school's emblem (shown in its frame while the spell has no picture) and colour (its glow under the pointer); null takes the chapter's.
/// <see cref="Rank"/>: a spell's rank, II and III shown on a badge at its picture's corner (0 for a warcry).
/// </summary>
public sealed record SpellBookEntry(
    string Name,
    string Label,
    SpellCategory Category,
    Texture2D? Icon,
    string Detail,
    string? Refusal,
    string Tip,
    Action? Picked,
    Func<bool, InfoSheet?>? Info,
    Texture2D? Emblem = null,
    Color? Glow = null,
    int Rank = 0,
    int Tier = 0);

/// <summary>
/// A chapter of the book, behind its bookmark: a school's spells (in the school's colour, with its emblem), or the warcries. <see cref="Spells"/>:
/// its lines are spells, gathered into the book's first chapter, every spell together; false for the warcries.
/// </summary>
public sealed record SpellBookChapter(string Title, Color Colour, Texture2D? Emblem, IReadOnlyList<SpellBookEntry> Entries, bool Spells = true);

/// <summary>
/// What a spell book shows: whose it is (not shown: a new owner opens the book afresh), the mana there is now ("23"), the categories its top
/// tabs sort by (after "All"; the battle's book has no world map tab), and its chapters (the six schools, then the warcries), always all of them
/// so the bookmarks keep their places. <see cref="Note"/>: the mana plaque's tooltip (the most mana, the spells its artifacts lend); null for
/// the word alone.
/// </summary>
public sealed record SpellBookContent(
    string Owner, string Mana, IReadOnlyList<SpellCategory> Categories, IReadOnlyList<SpellBookChapter> Chapters, string? Note = null)
{
    /// <summary>A key that changes whenever anything shown does, so a book redraws only then.</summary>
    public string Key => string.Join(
        '|',
        Owner,
        Mana,
        Note,
        string.Join(',', Categories),
        string.Join(';', Chapters.Select(c =>
            c.Title + "=" + string.Join('/', c.Entries.Select(e => $"{e.Label}~{e.Category}~{e.Detail}~{e.Refusal}~{e.Picked is null}")))));
}
