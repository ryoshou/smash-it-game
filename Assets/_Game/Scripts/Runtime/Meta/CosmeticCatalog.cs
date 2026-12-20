using System;
using UnityEngine;

namespace Game.Meta
{
    public enum CosmeticKind { Cat, Hat }

    [Serializable]
    public sealed class CosmeticItem
    {
        public string id;
        public CosmeticKind kind;
        [Tooltip("Stars. 0 = free, always owned.")]
        public int price;
        [Tooltip("Cats: the skin (the cat's object name) to show.")]
        public string catSkin;
        [Tooltip("Hats: the model worn on the cat's HatSpot; empty until the hat is made, and the Closet hides it.")]
        public GameObject hatPrefab;
    }

    /// <summary>Everything the Closet sells: whole cats and hats, with their star prices.</summary>
    [CreateAssetMenu(menuName = "Smash/Cosmetic Catalog")]
    public sealed class CosmeticCatalog : ScriptableObject
    {
        /// <summary>The free orange cat: the default skin and the id a save wears at the start.</summary>
        public const string DefaultCat = "Cat";

        public CosmeticItem[] items = new CosmeticItem[0];

        public CosmeticItem Find(string id)
        {
            if (string.IsNullOrEmpty(id) || items == null) return null;
            foreach (var item in items)
                if (item != null && item.id == id) return item;
            return null;
        }
    }
}
