using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The puzzle map's cells (<see cref="PuzzleMapPanel"/>, ADR-140): open pieces show the terrain, darker under the objects that stay
/// (<see cref="GrailRules.ShowsOnPuzzle"/>), never their owners; closed pieces show the player's faction picture, or parchment without one.
/// </summary>
public partial class PuzzleCanvas : Control
{
    public const float CellPixels = 24;
    private static readonly Color Parchment = new(0.78f, 0.69f, 0.50f);
    private PuzzleReport? _puzzle;
    private Texture2D? _picture;

    /// <summary>Shows <paramref name="puzzle"/>; <paramref name="picture"/> covers the closed pieces (parchment when null).</summary>
    public void Display(PuzzleReport? puzzle, Texture2D? picture)
    {
        (_puzzle, _picture) = (puzzle, picture);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var whole = new Rect2(Vector2.Zero, Size);
        if (_picture is { } picture)
        {
            DrawTextureRect(picture, whole, tile: false);
        }
        else
        {
            DrawRect(whole, Parchment);
        }

        if (_puzzle is not { } puzzle)
        {
            return;
        }

        const int side = GrailRules.PuzzleSize;
        foreach (var cell in puzzle.Cells)
        {
            var color = cell.Terrain is { } terrain ? Palette.ForTerrain(terrain) : Colors.Black;
            DrawRect(new Rect2(cell.Index % side * CellPixels, cell.Index / side * CellPixels, CellPixels, CellPixels),
                cell.Occupied ? color.Darkened(0.55f) : color);
        }

        // The pieces' edges, so the puzzle reads as pieces.
        var edge = new Color(0.35f, 0.28f, 0.18f);
        for (var line = 0; line <= side; line += GrailRules.PieceSize)
        {
            DrawLine(new Vector2(line * CellPixels, 0), new Vector2(line * CellPixels, side * CellPixels), edge, 2);
            DrawLine(new Vector2(0, line * CellPixels), new Vector2(side * CellPixels, line * CellPixels), edge, 2);
        }

        if (puzzle.Mark is { } mark)
        {
            var at = new Vector2(mark % side * CellPixels, mark / side * CellPixels);
            var cross = new Color(0.85f, 0.1f, 0.1f);
            DrawLine(at + new Vector2(4, 4), at + new Vector2(CellPixels - 4, CellPixels - 4), cross, 4);
            DrawLine(at + new Vector2(CellPixels - 4, 4), at + new Vector2(4, CellPixels - 4), cross, 4);
        }
    }
}
