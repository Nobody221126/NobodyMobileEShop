namespace NobodyMobileEShop;

internal sealed class ShopOpenGuard
{
    internal const float RequestWindowSeconds = 5;
    private float? _requestedAt;

    internal bool IsPending => _requestedAt.HasValue;

    internal bool TryBegin(float now, bool shopShowing, bool shopLoading)
    {
        if (IsPending || shopShowing || shopLoading)
            return false;
        _requestedAt = now;
        return true;
    }

    internal bool HasTimedOut(float now, bool shopLoading) =>
        _requestedAt is float requestedAt && !shopLoading && now - requestedAt >= RequestWindowSeconds;

    internal void Finish() => _requestedAt = null;
}
