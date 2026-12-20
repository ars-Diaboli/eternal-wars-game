using Godot;

namespace EternalWars.Godot.UI;

/// <summary>
/// The least sizes of controls (ADR-459), beside <see cref="UiSpacing"/>: the sizes that recur for one role (a dialog's text, an editor
/// dialog's button, a lobby's chat) by name, and every control's least size through <see cref="Width"/>, <see cref="Height"/>,
/// <see cref="Size(float, float)"/> or <see cref="Square"/>, which know the variant (<see cref="UiTheme.Compact"/>, the map editor's, ADR-250):
/// <see cref="CompactScale"/> is the one switch for the editor's sizes. A size used once stays a number at its place, still through these.
/// A widget's own measure (a portrait, a slot, a tile) stays a constant of the widget. A test keeps literal least sizes out of the panels.
/// </summary>
public static class UiSizes
{
    /// <summary>How the compact variant scales the sizes: 1 keeps the game's numbers in the editor.</summary>
    public const float CompactScale = 1f;

    /// <summary>The scale of the variant in use.</summary>
    public static float Scale => UiTheme.Compact ? CompactScale : 1f;

    /// <summary>A least width of <paramref name="width"/>, no least height.</summary>
    public static Vector2 Width(float width) => new(width * Scale, 0);

    /// <summary>A least height of <paramref name="height"/>, no least width.</summary>
    public static Vector2 Height(float height) => new(0, height * Scale);

    /// <summary>A least size of <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static Vector2 Size(float width, float height) => new(width * Scale, height * Scale);

    /// <summary>A least size of <paramref name="size"/>.</summary>
    public static Vector2 Size(Vector2 size) => size * Scale;

    /// <summary>A square of <paramref name="side"/>.</summary>
    public static Vector2 Square(float side) => Size(side, side);

    // Wrapping text (a label's least width, so it wraps at words, not letters).

    // Two wrapping widths (ADR-470): a panel's or a window's text, and a screen's message.

    /// <summary>
    /// A small panel's or a window's text: a dwelling's, a notice's, the end-turn question's; a question, a confirmation, the hand-over, the game's
    /// result, the marketplace; auto-combat and the result over the battle.
    /// </summary>
    public const int DialogTextWidth = 420;

    /// <summary>
    /// A screen's message or note: the multiplayer, lobby, pause and saved-game screens, the spell book's status, a quest; the game menu's, the
    /// adventure intel's, the play-test's command and problem.
    /// </summary>
    public const int MessageWidth = 520;

    /// <summary>A wrapping text line on the town and hero screens (status, stats, skill descriptions).</summary>
    public const int ScreenTextWidth = 600;

    // Columns, fields and pickers.

    /// <summary>A screen's column of rows: the exchange's hero, the spell book, the campaign's and the saved game's rows.</summary>
    public const int ScreenColumnWidth = 560;

    /// <summary>A map seed's field (the new-game options, the editor's Generate).</summary>
    public const int SeedFieldWidth = 220;

    /// <summary>A name's or an address's field: a replay's name, the player's name and the host's address in multiplayer.</summary>
    public const int NameFieldWidth = 260;

    /// <summary>A setting's drop-down: the combat speed.</summary>
    public const int SettingPickerWidth = 160;

    /// <summary>The first column of the kingdom overview's table: a row's title.</summary>
    public const int TableTitleWidth = 150;

    /// <summary>A seat's "joined" column in a LAN lobby.</summary>
    public const int JoinedWidth = 110;

    /// <summary>A caption before a slider dialog's line.</summary>
    public const int SliderCaptionWidth = 130;

    /// <summary>A window of tables: the kingdom overview, the leaderboard.</summary>
    public static readonly Vector2 TableWindowSize = new(1024, 460);

    /// <summary>The chat beside a LAN lobby (the host's new-game screen, a saved game's lobby).</summary>
    public static readonly Vector2 LobbyChatSize = new(300, 320);

    // The adventure map's lists.

    /// <summary>
    /// The picture's height in an entry of the adventure map's town and hero lists (ADR-553): the town's view and the hero's portrait stand as
    /// tall, the entries as tall as each other.
    /// </summary>
    public const int ListPictureHeight = 60;

    /// <summary>A list entry's picture's margin inside the entry's rim, on each side.</summary>
    public const int ListPictureInset = 2;

    /// <summary>A town or hero list entry's height: its picture and the margin above and below.</summary>
    public const int ListEntryHeight = ListPictureHeight + (2 * ListPictureInset);

    /// <summary>A difficulty's chess piece on the new-game screen's difficulty row, the victory screen and the leaderboard (ADR-225).</summary>
    public const int DifficultyPiece = 48;

    // The town and hero screens.

    /// <summary>A labelled row on the town screen: the governor, a caravan's dwelling or provider.</summary>
    public const int TownRowWidth = 360;

    /// <summary>A dwelling's line and the blacksmith's caption on the town screen.</summary>
    public const int TownLineWidth = 240;

    /// <summary>A column of the town's building tree.</summary>
    public const int BuildingColumnWidth = 170;

    /// <summary>The name before a row of army slots, and the tavern's caption, on the town screen.</summary>
    public const int ArmyNameWidth = 110;

    /// <summary>A level's caption in the mage guild's and the war lodge's windows.</summary>
    public const int TownLevelLabelWidth = 90;

    /// <summary>A slot of the paper doll on the hero screen.</summary>
    public const int DollSlotWidth = 190;

    // The map editor.

    /// <summary>A button of an editor dialog: OK, Cancel, Close, Back, Next, Undo, Redo.</summary>
    public const int DialogButtonWidth = 110;

    /// <summary>A number box in an editor dialog or the template inspector.</summary>
    public const int NumberFieldWidth = 110;

    /// <summary>A row's caption in an editor form (Generate, the new-map wizard).</summary>
    public const int FormLabelWidth = 100;

    /// <summary>A picker or a short field in an editor form: a drop-down, a key, a player's name, a quest's id.</summary>
    public const int FormPickerWidth = 150;

    /// <summary>An event's name field.</summary>
    public const int EventNameWidth = 180;

    /// <summary>A map variable's name and its field in the events panel.</summary>
    public const int EventVariableWidth = 160;

    /// <summary>The search field of the command palette and of Go to.</summary>
    public const int SearchFieldWidth = 520;

    /// <summary>The list under the search field of the command palette and of Go to.</summary>
    public static readonly Vector2 SearchListSize = new(520, 340);

    /// <summary>The Generate panel's texts.</summary>
    public const int GenerateTextWidth = 440;

    /// <summary>The new-map wizard's texts.</summary>
    public const int WizardTextWidth = 620;

    /// <summary>The new-map wizard's width and height fields.</summary>
    public const int MapSideFieldWidth = 120;

    /// <summary>The object browser's quiet texts beside a card's picture.</summary>
    public const int BrowserTextWidth = 100;

    /// <summary>A free text in the inspector: a sign's or a box's message.</summary>
    public const int InspectorTextWidth = 260;

    /// <summary>A sphinx's riddle field in the inspector, and its caption.</summary>
    public const int InspectorFieldWidth = 280;

    /// <inheritdoc cref="InspectorFieldWidth"/>
    public const int InspectorFieldLabelWidth = 90;

    /// <summary>A town's name in the inspector.</summary>
    public const int InspectorNameWidth = 160;

    /// <summary>A wrapping note in the inspector (the arena place).</summary>
    public const int InspectorNoteWidth = 300;

    /// <summary>A terrain swatch's side in the editor's Terrain tool: seven to a row of the panel at its narrowest.</summary>
    public const int TerrainSwatch = 28;
}
