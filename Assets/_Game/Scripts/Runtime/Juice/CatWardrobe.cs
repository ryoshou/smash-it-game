using System.Collections.Generic;
using UnityEngine;

namespace Game.Juice
{
    /// <summary>
    /// Dresses the cat (Stars, Closet and Reminders spec): shows the worn cat through <see cref="CatRoster"/> and puts the
    /// worn hat on that cat's HatSpot. One instance is kept per hat prefab and moved between cats, so wearing the same hat
    /// twice never makes a new one. Hats are one standard size worn unchanged: local zero, scale 1, no colliders.
    /// </summary>
    public sealed class CatWardrobe : MonoBehaviour
    {
        public const string HatSpotName = "HatSpot";

        [SerializeField] private CatRoster roster;

        private readonly Dictionary<GameObject, GameObject> hats = new Dictionary<GameObject, GameObject>();
        private GameObject worn;

        /// <summary>Shows that cat wearing that hat (null: bare). An unknown skin is logged and changes nothing.</summary>
        public void Apply(string catSkin, GameObject hatPrefab)
        {
            int index = roster.IndexOf(catSkin);
            if (index < 0)
            {
                Debug.LogError($"{nameof(CatWardrobe)}: no cat named '{catSkin}' in the roster.", this);
                return;
            }
            if (index != roster.Current || !roster.CurrentAnimator.gameObject.activeInHierarchy) roster.Show(index);
            if (worn != null) worn.SetActive(false);
            worn = null;
            if (hatPrefab == null) return;
            var spot = SpotOf(roster.CurrentAnimator);
            if (spot == null)
            {
                Debug.LogError($"{nameof(CatWardrobe)}: cat '{catSkin}' has no {HatSpotName}.", this);
                return;
            }
            worn = HatFor(hatPrefab);
            worn.transform.SetParent(spot, false);
            worn.transform.localPosition = Vector3.zero;
            worn.transform.localRotation = Quaternion.identity;
            worn.transform.localScale = Vector3.one;
            worn.SetActive(true);
        }

        private GameObject HatFor(GameObject prefab)
        {
            if (hats.TryGetValue(prefab, out var hat) && hat != null) return hat;
            hat = Instantiate(prefab);
            foreach (var collider in hat.GetComponentsInChildren<Collider>(true)) Destroy(collider);
            foreach (var body in hat.GetComponentsInChildren<Rigidbody>(true)) Destroy(body);
            hats[prefab] = hat;
            return hat;
        }

        private static Transform SpotOf(Animator cat)
        {
            foreach (var child in cat.GetComponentsInChildren<Transform>(true))
                if (child.name == HatSpotName) return child;
            return null;
        }
    }
}
