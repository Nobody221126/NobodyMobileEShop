using NobodyMobileEShop;

ShopOpenGuard guard = new();
Check(!guard.TryBegin(1, shopShowing: true, shopLoading: false), "open panel blocks request");
Check(!guard.TryBegin(1, shopShowing: false, shopLoading: true), "loading panel blocks request");
Check(guard.TryBegin(2, shopShowing: false, shopLoading: false), "first request accepted");
Check(!guard.TryBegin(2, shopShowing: false, shopLoading: false), "duplicate click blocked");
Check(!guard.HasTimedOut(6, shopLoading: false), "request still has time to load");
Check(!guard.HasTimedOut(8, shopLoading: true), "native load continues after request window");
Check(guard.HasTimedOut(8, shopLoading: false), "missing panel times out");
guard.Finish();
Check(guard.TryBegin(9, shopShowing: false, shopLoading: false), "retry after completion");

Box template = new(66, 100, 106, 140);
Box[] openGrid = { new(15, 100, 55, 140), template, new(117, 160, 157, 200) };
Box[] apps = { new(15, 100, 55, 140), template, new(117, 100, 157, 140) };
Check(ShortcutLayout.FindSlot(new Box(0, 0, 220, 210), template, openGrid) ==
    new Box(117, 100, 157, 140), "aligns with hiring app's column on the dBay row");
Box? freeRow = ShortcutLayout.FindSlot(new Box(0, 0, 220, 175), template, apps);
Check(freeRow is Box lower && lower.CenterX == template.CenterX &&
    lower.Top < template.Bottom - template.Height * ShortcutLayout.LabelHeightRatio,
    "next row clears dBay's label when its row is full");
Check(ShortcutLayout.FindSlot(new Box(0, 41, 157, 152), template, apps) is null,
    "desktop with space for the icon but not the label has no valid slot");
Check(ShortcutLayout.FindSlot(new Box(0, 0, 150, 210), template, openGrid) is Box clipped &&
    clipped.CenterY < template.CenterY, "offscreen column falls back to another row");
Check(ShortcutLayout.FindSlot(new Box(0, 0, 220, 175), template, Array.Empty<Box>()) is null,
    "layout waits for native apps");
Box artwork = new(-60, -66, 60, 66);
Box aligned = ShortcutLayout.AlignArtwork(artwork);
Check(Math.Abs(aligned.Width - 120 * 0.928f) < 0.001f &&
    Math.Abs(aligned.Height - 132 * 0.928f) < 0.001f &&
    Math.Abs(aligned.CenterX - artwork.CenterX) < 0.001f &&
    Math.Abs(aligned.CenterY - (artwork.CenterY + 132 * 0.049f)) < 0.001f,
    "artwork scales around its center and shifts upward by the original height");
Box fallback = ShortcutLayout.AlignArtwork(artwork, scale: false);
Check(Math.Abs(fallback.Width - artwork.Width) < 0.001f &&
    Math.Abs(fallback.Height - artwork.Height) < 0.001f &&
    Math.Abs(fallback.CenterY - (artwork.CenterY + 132 * 0.049f)) < 0.001f,
    "fallback retains its size and shifts upward");
Console.WriteLine("15 checks passed (open guard and shortcut layout).");

static void Check(bool condition, string test)
{
    if (!condition)
        throw new InvalidOperationException(test);
}
