using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using Godot;

namespace EternalWars.Godot.Shared.Map;

public partial class MapObjectsView
{
    private void RefreshCaptions()
    {
        foreach (var known in _drawn.Values)
        {
            SetCaption(known);
        }

        ShowPointedCaption();
    }

    // An entrance can become explored without any change to the remembered object.
    private void EntrancesRevealed(TilesRevealed change)
    {
        if (!_context.ShowObjectLabels || change.Player != _context.Viewer)
        {
            return;
        }

        foreach (var tile in change.Positions)
        {
            if (tile.Level == _level)
            {
                Refresh(_objectsAt.At(tile), tile);
                Refresh(_objectsAt.CoveredEntrance(tile), tile);
            }
        }

        ShowPointedCaption();

        void Refresh(MapObjectId? id, MapPosition tile)
        {
            if (id is { } key && _drawn.TryGetValue(key, out var known) && known.VisitPosition == tile)
            {
                SetCaption(known);
            }
        }
    }

    /// <summary>
    /// The object's caption as <see cref="MapCaptions"/> gives it from what is known of it (ADR-541), over its entrance: a caption kept from an object that no longer has one if it
    /// had none, its text set again if it reads otherwise, put away if it has none now.
    /// </summary>
    private void SetCaption(KnownObject known)
    {
        var text = MapCaptions.ForMap(known, _context.State, _context.Viewer, _context.ShowObjectLabels);
        var had = _captions.TryGetValue(known.Id, out var caption);
        if (text is null)
        {
            if (had)
            {
                _captions.Remove(known.Id);
                Spare(caption.Label);
            }

            return;
        }

        if (had)
        {
            if (caption.Text != text)
            {
                caption.Label.Text = text;
                _captions[known.Id] = (caption.Label, text);
            }

            return;
        }

        var position = MapSpace.ToGround(_context.State.Map, known.VisitPosition) + Palette.CaptionOffset(known.Definition.Kind);
        if (_spareCaptions.TryPop(out var label))
        {
            label.Text = text;
            label.Position = position;
            label.Visible = true;
        }
        else
        {
            label = new Label3D
            {
                Text = text,
                Position = position,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                PixelSize = 0.006f,
                Modulate = Colors.White,
                OutlineSize = 8,
                // MapCaptions gates labels on explored entrances. Keep remembered names legible under refog.
                OutlineRenderPriority = FogView.Priority + 1,
                RenderPriority = FogView.Priority + 2,
                VisibilityRangeEnd = CaptionRange,
                VisibilityRangeEndMargin = 2f,
                VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self,
            };
            AddChild(label);
        }

        _captions[known.Id] = (label, text);
    }

    /// <summary>A caption no object uses: hidden, showing only nearby again, kept for the next object that has one.</summary>
    private void Spare(Label3D label)
    {
        if (label == _pointedCaption)
        {
            label.VisibilityRangeEnd = CaptionRange;
            _pointedCaption = null;
        }

        label.Visible = false;
        _spareCaptions.Push(label);
    }

    /// <summary>The caption of the object under the pointer shows from any distance; the one that was there goes back to showing only nearby.</summary>
    private void ShowPointedCaption()
    {
        var pointed = _context.Pointed is { } tile && tile.Level == _level && _objectsAt.At(tile) is { } id && _captions.TryGetValue(id, out var caption)
            ? caption.Label
            : null;
        if (pointed == _pointedCaption)
        {
            return;
        }

        if (_pointedCaption is not null && IsInstanceValid(_pointedCaption))
        {
            _pointedCaption.VisibilityRangeEnd = CaptionRange;
        }

        _pointedCaption = pointed;
        if (pointed is not null)
        {
            pointed.VisibilityRangeEnd = 0; // no limit
        }
    }
}
