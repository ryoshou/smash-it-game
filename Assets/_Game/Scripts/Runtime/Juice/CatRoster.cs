using System;
using UnityEngine;

namespace Game.Juice
{
    /// <summary>
    /// The cats in the scene (orange first, then the coat variants, 2026-12-12); one is shown at a time. Each entry is
    /// a cat's Animator, under the cat's root object, whose name is the cat's skin name (Cat, Cat_Calico, Cat_Happy).
    /// </summary>
    public sealed class CatRoster : MonoBehaviour
    {
        [SerializeField] private Animator[] cats;

        public int Count => cats.Length;
        public int Current { get; private set; }
        public Animator CurrentAnimator => cats[Current];
        public string CurrentName => NameOf(Current);

        public string NameOf(int index) => cats[index].transform.parent.name;

        /// <summary>The index of the cat with that skin name, or -1.</summary>
        public int IndexOf(string name)
        {
            for (int i = 0; i < cats.Length; i++)
                if (NameOf(i) == name) return i;
            return -1;
        }

        /// <summary>Shows that cat, hides the others, and returns the shown cat's Animator.</summary>
        public Animator Show(int index)
        {
            if (index < 0 || index >= cats.Length)
                throw new ArgumentOutOfRangeException(nameof(index), index, $"cat index must be in [0, {cats.Length})");
            for (int i = 0; i < cats.Length; i++) cats[i].transform.parent.gameObject.SetActive(i == index);
            Current = index;
            return cats[index];
        }
    }
}
