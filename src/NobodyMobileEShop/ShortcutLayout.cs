using System;
using System.Collections.Generic;

namespace NobodyMobileEShop;

internal readonly record struct Box(float Left, float Bottom, float Right, float Top)
{
    internal float Width => Right - Left;
    internal float Height => Top - Bottom;
    internal float CenterX => (Left + Right) / 2;
    internal float CenterY => (Bottom + Top) / 2;

    internal bool Contains(Box other) =>
        Left <= other.Left && Bottom <= other.Bottom && Right >= other.Right && Top >= other.Top;

    internal bool Overlaps(Box other) =>
        Left < other.Right && Right > other.Left && Bottom < other.Top && Top > other.Bottom;
}

internal static class ShortcutLayout
{
    internal const float LabelHeightRatio = 0.28f;

    internal static Box AlignArtwork(Box bounds, bool scale = true)
    {
        float width = bounds.Width * (scale ? 0.928f : 1f);
        float height = bounds.Height * (scale ? 0.928f : 1f);
        float y = bounds.CenterY + bounds.Height * 0.049f;
        return new Box(bounds.CenterX - width / 2, y - height / 2,
            bounds.CenterX + width / 2, y + height / 2);
    }

    internal static Box? FindSlot(Box desktop, Box template, IReadOnlyList<Box> occupied)
    {
        if (template.Width <= 0 || template.Height <= 0 || occupied.Count == 0)
            return null;

        // Take the nearest free column to the right on dBay's row, using the actual app grid.
        Box? beside = null;
        foreach (Box app in occupied)
        {
            if (app.CenterX <= template.CenterX + template.Width / 2)
                continue;
            Box candidate = CenteredAt(template, app.CenterX, template.CenterY);
            if (Fits(candidate, desktop, occupied) &&
                (beside is null || candidate.CenterX < beside.Value.CenterX))
                beside = candidate;
        }
        if (beside is not null)
            return beside;

        // The next row leaves room for the existing app labels.
        float gap = Math.Max(3, template.Height * (LabelHeightRatio + 0.08f));
        float lowestAppEdge = template.Bottom;
        foreach (Box app in occupied)
            lowestAppEdge = Math.Min(lowestAppEdge, app.Bottom);

        Box? best = null;
        foreach (Box app in occupied)
        {
            Box candidate = CenteredAt(template, app.CenterX,
                lowestAppEdge - gap - template.Height / 2);
            if (Fits(candidate, desktop, occupied) && (best is null ||
                Math.Abs(candidate.CenterX - template.CenterX) < Math.Abs(best.Value.CenterX - template.CenterX)))
                best = candidate;
        }
        return best;
    }

    private static Box CenteredAt(Box template, float x, float y) =>
        new(x - template.Width / 2, y - template.Height / 2,
            x + template.Width / 2, y + template.Height / 2);

    private static bool Fits(Box icon, Box desktop, IReadOnlyList<Box> occupied)
    {
        Box footprint = WithLabel(icon);
        if (!desktop.Contains(footprint))
            return false;
        foreach (Box existing in occupied)
        {
            if (WithLabel(existing).Overlaps(footprint))
                return false;
        }
        return true;
    }

    private static Box WithLabel(Box icon) =>
        icon with { Bottom = icon.Bottom - icon.Height * LabelHeightRatio };
}
