using System.Collections;
using System.Linq;
using Game.Juice;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class WardrobeTests
    {
        private const string CalicoSkin = "Cat_Calico";
        private const string DefaultSkin = "Cat";
        private const string HatSpotName = "HatSpot";
        private const string TestHatName = "TestHat";

        private CatWardrobe wardrobe;
        private CatRoster roster;
        private GameObject hatPrefab;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            AppTestKit.ClearSave();
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            wardrobe = Object.FindAnyObjectByType<CatWardrobe>();
            roster = Object.FindAnyObjectByType<CatRoster>();
            Assert.IsNotNull(wardrobe, "scene has no CatWardrobe");
            hatPrefab = GameObject.CreatePrimitive(PrimitiveType.Cube); // has a collider, as a careless hat model might
            hatPrefab.name = TestHatName;
            hatPrefab.SetActive(false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(hatPrefab);
            AppTestKit.ClearSave();
        }

        private Transform SpotOf(string skin) =>
            roster.GetComponentsInChildren<Transform>(true)
                .First(t => t.name == HatSpotName && t.GetComponentInParent<Animator>(true).transform.parent.name == skin);

        private static string[] ShownCats(CatRoster cats) =>
            cats.GetComponentsInChildren<Animator>(true).Where(a => a.gameObject.activeInHierarchy)
                .Select(a => a.transform.parent.name).ToArray();

        private MeshRenderer[] Hats(bool includeInactive) =>
            roster.GetComponentsInChildren<MeshRenderer>(includeInactive).Where(r => r.name.StartsWith(TestHatName)).ToArray();

        [UnityTest]
        public IEnumerator Apply_WearsHatOnShownCat()
        {
            wardrobe.Apply(CalicoSkin, hatPrefab);
            yield return null;

            var hat = Hats(true).Single();
            Assert.AreEqual(SpotOf(CalicoSkin), hat.transform.parent);
            Assert.AreEqual(new[] { CalicoSkin }, ShownCats(roster));
            Assert.IsTrue(hat.gameObject.activeSelf);
            Assert.AreEqual(Vector3.zero, hat.transform.localPosition);
            Assert.AreEqual(Vector3.one, hat.transform.localScale);
            Assert.IsNull(hat.GetComponent<Collider>(), "a worn hat must not collide");
        }

        [UnityTest]
        public IEnumerator Apply_SamePrefabTwice_NoNewInstance()
        {
            wardrobe.Apply(CalicoSkin, hatPrefab);
            wardrobe.Apply(CalicoSkin, hatPrefab);
            yield return null;

            Assert.AreEqual(1, Hats(true).Length);
        }

        [UnityTest]
        public IEnumerator Apply_OtherCat_HatMovesToItsSpot()
        {
            wardrobe.Apply(CalicoSkin, hatPrefab);
            wardrobe.Apply(DefaultSkin, hatPrefab);
            yield return null;

            Assert.AreEqual(SpotOf(DefaultSkin), Hats(true).Single().transform.parent);
            Assert.AreEqual(new[] { DefaultSkin }, ShownCats(roster));
        }

        [UnityTest]
        public IEnumerator Apply_NullHat_HidesTheHat()
        {
            wardrobe.Apply(CalicoSkin, hatPrefab);

            wardrobe.Apply(CalicoSkin, null);
            yield return null;

            Assert.AreEqual(0, Hats(false).Length);
        }

        [UnityTest]
        public IEnumerator Apply_OtherHat_ReplacesTheFirst()
        {
            var second = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            second.name = TestHatName + "2";
            second.SetActive(false);
            wardrobe.Apply(CalicoSkin, hatPrefab);

            wardrobe.Apply(CalicoSkin, second);
            yield return null;

            var visible = Hats(false);
            Assert.AreEqual(1, visible.Length);
            Assert.AreEqual(TestHatName + "2(Clone)", visible[0].name);
            Object.Destroy(second);
        }

        [UnityTest]
        public IEnumerator Apply_UnknownCat_KeepsTheShownCat()
        {
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("no cat named 'Nope'"));

            wardrobe.Apply("Nope", hatPrefab);
            yield return null;

            Assert.AreEqual(new[] { DefaultSkin }, ShownCats(roster));
            Assert.AreEqual(0, Hats(true).Length);
        }
    }
}
