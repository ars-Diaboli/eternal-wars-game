using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>Size a report to the measured rows, leaving its header and frame outside the scroll (ADR-699).</summary>
internal static class ReportLayout
{
    public static void Fit(PanelContainer window, ScrollContainer scroll, Control rows, Control? townArea = null, bool fitColumns = false)
    {
        scroll.KeepBarRoom(horizontal: true);
        scroll.FollowFocus = true;

        void Measure()
        {
            if (!scroll.IsVisibleInTree())
            {
                return;
            }

            var room = townArea is null
                ? window.GetViewportRect().Size - new Vector2(2 * UiSpacing.ScreenEdge, 2 * (StatusBar.Height + UiSpacing.ScreenEdge))
                : townArea.Size - new Vector2(8 * UiSpacing.ScreenEdge, (fitColumns ? 2 : 4) * UiSpacing.ScreenEdge);
            var frame = window.GetCombinedMinimumSize().Y - scroll.GetCombinedMinimumSize().Y;
            var content = rows.GetCombinedMinimumSize();
            var requiredWidth = content.X + scroll.GetVScrollBar().GetCombinedMinimumSize().X;
            // Caravan cards wrap to the town window's width. Plain report grids have measured column widths.
            var preferredWidth = townArea is null || fitColumns ? requiredWidth : UiSizes.Width(1060).X - 2 * UiSpacing.ScreenPadding;
            var width = Math.Min(preferredWidth, room.X - 2 * UiSpacing.ScreenPadding);
            var height = content.Y + (width < requiredWidth ? scroll.GetHScrollBar().GetCombinedMinimumSize().Y : 0);
            scroll.CustomMinimumSize = new Vector2(Math.Max(0, width), Math.Max(0, Math.Min(height, room.Y - frame)));
        }

        rows.MinimumSizeChanged += Measure;
        window.MinimumSizeChanged += Measure;
        scroll.VisibilityChanged += Measure;
        if (townArea is null)
        {
            var viewport = window.GetViewport();
            viewport.SizeChanged += Measure;
            window.TreeExiting += () => viewport.SizeChanged -= Measure;
        }
        else
        {
            townArea.Resized += Measure;
            window.TreeExiting += () => townArea.Resized -= Measure;
        }

        Measure();
    }
}
