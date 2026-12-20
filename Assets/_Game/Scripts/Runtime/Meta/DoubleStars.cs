namespace Game.Meta
{
    /// <summary>The optional "watch an ad to double this win's stars" offer.</summary>
    public static class DoubleStars
    {
        /// <summary>Shown only when the win added stars, a rewarded ad is ready, and it was not used on this win. An ad
        /// closed before the end leaves <paramref name="used"/> false, so the offer stays.</summary>
        public static bool IsOffered(int added, bool rewardedReady, bool used) => added > 0 && rewardedReady && !used;
    }
}
