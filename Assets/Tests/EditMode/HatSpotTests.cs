using System.Linq;
using Game.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The generated cat prefabs carry one HatSpot on the crown, under the Head bone, the same for every hat.</summary>
    public sealed class HatSpotTests
    {
        private const string HeadBone = "Head";

        private static GameObject Prefab(string skin) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/{skin}.prefab");

        private static Transform Find(GameObject root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

        [Test]
        public void EveryCat_HasHatSpotUnderHead([ValueSource(typeof(CatAnimatorBuilder), nameof(CatAnimatorBuilder.Skins))] string skin)
        {
            var head = Find(Prefab(skin), HeadBone);

            var spot = head.Find(HatSpotBuilder.SpotName);

            Assert.IsNotNull(spot, $"{skin} has no HatSpot under {HeadBone}");
            Assert.AreEqual(Quaternion.identity, spot.localRotation);
        }

        [Test]
        public void EveryCat_HasExactlyOneHatSpot([ValueSource(typeof(CatAnimatorBuilder), nameof(CatAnimatorBuilder.Skins))] string skin)
        {
            var spots = Prefab(skin).GetComponentsInChildren<Transform>(true).Count(t => t.name == HatSpotBuilder.SpotName);

            Assert.AreEqual(1, spots);
        }

        [Test]
        public void EveryCat_HatSpotSitsAboveTheHeadBoneAtItsCentre([ValueSource(typeof(CatAnimatorBuilder), nameof(CatAnimatorBuilder.Skins))] string skin)
        {
            var spot = Find(Prefab(skin), HatSpotBuilder.SpotName);

            Assert.AreEqual(0f, spot.localPosition.x, 1e-4f);
            Assert.AreEqual(0f, spot.localPosition.z, 1e-4f);
            Assert.Greater(spot.localPosition.y, 0f);
        }

        [Test]
        public void EveryCat_HatSpotHasWorldScaleOne([ValueSource(typeof(CatAnimatorBuilder), nameof(CatAnimatorBuilder.Skins))] string skin)
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(skin));
            try
            {
                var scale = Find(root, HatSpotBuilder.SpotName).lossyScale;

                Assert.AreEqual(1f, scale.x, 1e-3f);
                Assert.AreEqual(scale.x, scale.y, 1e-4f);
                Assert.AreEqual(scale.x, scale.z, 1e-4f);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
