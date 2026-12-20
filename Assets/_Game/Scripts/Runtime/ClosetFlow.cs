using System;
using Game.Meta;
using Game.UI;

namespace Game
{
    /// <summary>
    /// What the Closet panel's taps do: try an item on the cat without saving, buy / wear / take off with the save and the
    /// analytics, and put the saved cat and hat back when it closes. Plain C#, owned by AppController.
    /// </summary>
    public sealed class ClosetFlow
    {
        private readonly Profile profile;
        private readonly CosmeticCatalog catalog;
        private readonly UiStrings strings;
        private readonly ClosetPanel panel;
        private readonly Action<CosmeticItem, CosmeticItem> dress;
        private readonly Action<AnalyticsEvent> report;
        private readonly Action onClosed;

        /// <param name="dress">Shows that cat wearing that hat (null: bare) on the real cat.</param>
        public ClosetFlow(Profile profile, CosmeticCatalog catalog, UiStrings strings, ClosetPanel panel,
            Action<CosmeticItem, CosmeticItem> dress, Action<AnalyticsEvent> report, Action onClosed)
        {
            this.profile = profile;
            this.catalog = catalog;
            this.strings = strings;
            this.panel = panel;
            this.dress = dress;
            this.report = report;
            this.onClosed = onClosed;
        }

        public void Open() => panel.Show(catalog, profile.Data, strings, TryOn, Buy, Wear, TakeOffHat, Close);

        /// <summary>Hides the panel and puts the saved cat and hat back, as when the app leaves the screen.</summary>
        public void Dismiss()
        {
            panel.Hide();
            DressWorn();
        }

        private void TryOn(CosmeticItem item) => dress(panel.TriedCat, panel.TriedHat);

        private void Buy(CosmeticItem item)
        {
            if (profile.BuyItem(item)) report(AnalyticsEvents.ClosetBuy(item.id, item.price, profile.Data.stars));
            Settle();
        }

        private void Wear(CosmeticItem item)
        {
            bool isChange = Closet.StateOf(profile.Data, item) == ItemState.Owned;
            if (profile.WearItem(item) && isChange) report(AnalyticsEvents.ClosetWear(item.id));
            Settle();
        }

        private void TakeOffHat()
        {
            profile.TakeOffHat();
            Settle();
        }

        private void Close()
        {
            Dismiss();
            onClosed();
        }

        /// <summary>After a change: the cat shows the saved state and the panel the new balance and states.</summary>
        private void Settle()
        {
            DressWorn();
            panel.Refresh(profile.Data);
        }

        private void DressWorn() => dress(Closet.WornCat(profile.Data, catalog), Closet.WornHat(profile.Data, catalog));
    }
}
