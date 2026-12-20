using System;
using System.Collections.Generic;

namespace Game.Meta
{
    public enum ItemState { CantAfford, Buyable, Owned, Worn }

    /// <summary>
    /// The Closet's rules over a save: what is owned (a price of 0 always is), what is worn, buying and wearing. A worn
    /// id that is unknown or not owned reads as the orange cat / no hat, so an old or edited save never breaks.
    /// </summary>
    public static class Closet
    {
        public static ItemState StateOf(SaveData save, CosmeticItem item)
        {
            if (IsOwned(save, item)) return IsWorn(save, item) ? ItemState.Worn : ItemState.Owned;
            return save.stars >= item.price ? ItemState.Buyable : ItemState.CantAfford;
        }

        /// <summary>Spends the price, owns the item and wears it. False (nothing changes) unless it is buyable.</summary>
        public static bool TryBuy(SaveData save, CosmeticItem item)
        {
            if (item == null || StateOf(save, item) != ItemState.Buyable) return false;
            if (!StarLedger.TrySpend(save, item.price)) return false;
            Array.Resize(ref save.owned, save.owned.Length + 1);
            save.owned[save.owned.Length - 1] = item.id;
            Put(save, item);
            return true;
        }

        /// <summary>Wears an owned item (a cat replaces the cat, a hat the hat). Already worn is true and changes nothing.</summary>
        public static bool Wear(SaveData save, CosmeticItem item)
        {
            if (item == null || !IsOwned(save, item)) return false;
            if (!IsWorn(save, item)) Put(save, item);
            return true;
        }

        public static void TakeOffHat(SaveData save) => save.wornHat = "";

        public static CosmeticItem WornCat(SaveData save, CosmeticCatalog catalog)
        {
            var worn = catalog.Find(save.wornCat);
            return worn != null && worn.kind == CosmeticKind.Cat && IsOwned(save, worn)
                ? worn
                : catalog.Find(CosmeticCatalog.DefaultCat);
        }

        public static CosmeticItem WornHat(SaveData save, CosmeticCatalog catalog)
        {
            var worn = catalog.Find(save.wornHat);
            return worn != null && worn.kind == CosmeticKind.Hat && IsOwned(save, worn) ? worn : null;
        }

        /// <summary>
        /// What the Closet lists for a kind, in catalog order. A hat with no model yet is left out, so a hat that is not
        /// made never sells.
        /// </summary>
        public static List<CosmeticItem> Shelf(CosmeticCatalog catalog, CosmeticKind kind)
        {
            var shelf = new List<CosmeticItem>();
            foreach (var item in catalog.items)
            {
                if (item == null || item.kind != kind) continue;
                if (kind == CosmeticKind.Hat && item.hatPrefab == null) continue;
                shelf.Add(item);
            }
            return shelf;
        }

        /// <summary>The cheapest item not owned (catalog order breaks ties); null when everything is owned.</summary>
        public static CosmeticItem NearestUnowned(SaveData save, CosmeticCatalog catalog)
        {
            CosmeticItem nearest = null;
            foreach (var item in catalog.items)
            {
                if (item == null || IsOwned(save, item)) continue;
                if (nearest == null || item.price < nearest.price) nearest = item;
            }
            return nearest;
        }

        private static bool IsOwned(SaveData save, CosmeticItem item) =>
            item.price <= 0 || (save.owned != null && Array.IndexOf(save.owned, item.id) >= 0);

        private static bool IsWorn(SaveData save, CosmeticItem item) =>
            item.id == (item.kind == CosmeticKind.Cat ? save.wornCat : save.wornHat);

        private static void Put(SaveData save, CosmeticItem item)
        {
            if (item.kind == CosmeticKind.Cat) save.wornCat = item.id;
            else save.wornHat = item.id;
        }
    }
}
