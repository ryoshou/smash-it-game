using Game.Meta;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>v1 ships without purchases (Play soft-launch spec §5.1): the switch hides No Ads and Restore.</summary>
    public sealed class StoreUiTests
    {
        [Test]
        public void NoAdsButton_HiddenWhenPurchasesOff_EvenWithoutRemoveAds() =>
            Assert.IsFalse(StoreUi.ShowNoAds(purchasesEnabled: false, ownsRemoveAds: false));

        [Test]
        public void NoAdsButton_ShownWhenPurchasesOnAndNotOwned() =>
            Assert.IsTrue(StoreUi.ShowNoAds(purchasesEnabled: true, ownsRemoveAds: false));

        [Test]
        public void NoAdsButton_HiddenWhenOwned() =>
            Assert.IsFalse(StoreUi.ShowNoAds(purchasesEnabled: true, ownsRemoveAds: true));

        [Test]
        public void Restore_FollowsPurchasesSwitch()
        {
            Assert.IsFalse(StoreUi.ShowRestore(purchasesEnabled: false));
            Assert.IsTrue(StoreUi.ShowRestore(purchasesEnabled: true));
        }
    }
}
