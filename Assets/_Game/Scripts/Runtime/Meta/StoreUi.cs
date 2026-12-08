namespace Game.Meta
{
    /// <summary>Which purchase controls show. v1 ships without purchases (AppConfig.purchasesEnabled off).</summary>
    public static class StoreUi
    {
        public static bool ShowNoAds(bool purchasesEnabled, bool ownsRemoveAds) => purchasesEnabled && !ownsRemoveAds;

        public static bool ShowRestore(bool purchasesEnabled) => purchasesEnabled;
    }
}
