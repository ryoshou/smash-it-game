using System.Collections.Generic;
using System.Linq;
using Game.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// A backdrop piece that stands on another (flags on a shelf, a kettle on a stove) must stand on a flat, level part
    /// of it: a real flag could not balance on a cactus or a dome, nor hover above a shelf. Each piece's lowest points are
    /// traced straight down onto whatever is under them; the points that touch must mostly face up and reach round the
    /// piece's centre (or it would tip), and a piece with something just under it must touch it.
    /// </summary>
    public sealed class BackdropStackingTests
    {
        private const float FloorHeight = 0.02f;     // bases this low stand on the floor or a rug
        private const float ProbeAbove = 0.03f;      // trace starts this far above a base point …
        private const float ProbeDepth = 0.15f;      // … and looks this far down for a support
        private const float ContactGap = 0.01f;      // a support this close under the base touches it
        private const int MinLevelContacts = 3;      // fewer level contact points cannot hold a piece up
        private const float MinLevelNormalY = 0.9f;  // about 25° from level: steeper is a slope, a dome or a cactus
        private const int MaxBasePoints = 64;
        // The Kitchen's kettle stands between two burners on one grate bar, too thin for its base points to span: it needs
        // a placement that sees the bars, so only the centre check leaves it out.
        private const string OnThinBars = "kettle";
        private const string HungPicture = "pictureframe_";
        private const string StandingPicture = "pictureframe_standing"; // stands on a table: checked as a stacked piece
        private const float PictureClearance = 0.05f; // wall that shows between a hung picture and the pieces under it
        private const float NearTheWall = 0.2f;       // pieces this close in front of a picture hide it from the player

        private static readonly string[] Backdrops =
        {
            HomeOfficeBuilder.BackdropPath, KitchenBuilder.BackdropPath, CafeBuilder.BackdropPath,
            LibraryBuilder.BackdropPath, GamingDenBuilder.BackdropPath, GardenBuilder.BackdropPath,
            GameNightBuilder.BackdropPath, HauntedHallBuilder.BackdropPath, DinerBuilder.BackdropPath,
            BakeryBuilder.BackdropPath, ToyRoomBuilder.BackdropPath, MarketBuilder.BackdropPath,
            BirthdayBashBuilder.BackdropPath,
        };

        [TestCaseSource(nameof(Backdrops))]
        public void StackedPieces_StandOnFlatLevelTops(string backdropPath)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(backdropPath));
            var pieces = Pieces(root);
            var owner = AddMeshColliders(pieces);
            Physics.SyncTransforms();

            var problems = pieces.Select(p => Check(p, owner)).Where(m => m != null).ToList();

            Assert.IsEmpty(problems, $"{backdropPath}:\n" + string.Join("\n", problems));
        }

        /// <summary>
        /// A picture on the wall hangs clear of what stands under it: books on a shelf must not hide or cut into it.
        /// Picture against picture is not checked: the Home Office's two frames meet, and that look is the owner's call.
        /// </summary>
        [TestCaseSource(nameof(Backdrops))]
        public void HungPictures_ClearThePiecesUnderThem(string backdropPath)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(backdropPath));
            var pieces = Pieces(root).Where(p => !p.name.StartsWith("RoomShell")).ToList();
            var pictures = pieces.Where(IsHungPicture).ToList();

            var problems = (from picture in pictures
                from piece in pieces.Except(pictures)
                where Hides(RoomKit.WorldBounds(piece), RoomKit.WorldBounds(picture))
                select $"{piece.name} covers the bottom of {picture.name}").ToList();

            Assert.IsEmpty(problems, $"{backdropPath}:\n" + string.Join("\n", problems));
        }

        private static bool IsHungPicture(GameObject piece) =>
            piece.name.StartsWith(HungPicture) && !piece.name.StartsWith(StandingPicture);

        private static bool Hides(Bounds piece, Bounds picture) =>
            piece.max.x > picture.min.x && piece.min.x < picture.max.x
            && piece.max.z > picture.min.z - NearTheWall
            && piece.min.y < picture.max.y && piece.max.y > picture.min.y - PictureClearance;

        private static List<GameObject> Pieces(GameObject root)
        {
            var pieces = new List<GameObject>();
            foreach (Transform child in root.transform)
                if (child.GetComponentInChildren<MeshFilter>() != null) pieces.Add(child.gameObject);
            return pieces;
        }

        private static Dictionary<Collider, GameObject> AddMeshColliders(List<GameObject> pieces)
        {
            var owner = new Dictionary<Collider, GameObject>();
            foreach (var piece in pieces)
            foreach (var filter in piece.GetComponentsInChildren<MeshFilter>())
            {
                var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                owner[collider] = piece;
            }
            return owner;
        }

        /// <summary>Null when the piece is fine; otherwise one line saying what it stands on and how.</summary>
        private static string Check(GameObject piece, Dictionary<Collider, GameObject> owner)
        {
            if (IsHungPicture(piece)) return null; // the wall holds it; HungPictures_ClearThePiecesUnderThem checks it
            var basePoints = BasePoints(piece);
            if (basePoints.Count == 0 || basePoints[0].y < FloorHeight) return null;
            float baseY = basePoints[0].y;

            int level = 0, sloped = 0;
            float nearestGap = float.MaxValue;
            GameObject support = null;
            var contacts = new List<Vector3>();
            foreach (var point in basePoints)
            {
                if (!TraceDown(point, piece, owner, out var hit)) continue;
                float gap = baseY - hit.point.y;
                nearestGap = Mathf.Min(nearestGap, gap);
                support = owner[hit.collider];
                if (gap > ContactGap) continue; // under the base but not touching it (a bevel, a lower ledge)
                contacts.Add(hit.point);
                if (hit.normal.y < MinLevelNormalY) sloped++;
                else level++;
            }

            if (support == null) return null; // hangs on a wall: nothing close under it
            if (level + sloped == 0) return $"{piece.name} floats {nearestGap * 100f:F0} cm above {support.name}";
            if (sloped > level) return $"{piece.name} rests on a curve of {support.name} ({sloped} sloped, {level} level contacts)";
            if (level < MinLevelContacts) return $"{piece.name} balances on {level} level points of {support.name}";
            if (!piece.name.StartsWith(OnThinBars) && !IsHeldUnderItsCentre(basePoints, contacts))
                return $"{piece.name} perches on an edge of {support.name}: its centre is not over what holds it";
            return null;
        }

        /// <summary>The middle of the base lies within the span of the contacts, seen from above.</summary>
        private static bool IsHeldUnderItsCentre(List<Vector3> basePoints, List<Vector3> contacts)
        {
            float x = (basePoints.Min(p => p.x) + basePoints.Max(p => p.x)) / 2f;
            float z = (basePoints.Min(p => p.z) + basePoints.Max(p => p.z)) / 2f;
            return contacts.Min(c => c.x) <= x && x <= contacts.Max(c => c.x)
                && contacts.Min(c => c.z) <= z && z <= contacts.Max(c => c.z);
        }

        private static List<Vector3> BasePoints(GameObject piece)
        {
            var basePoints = RoomKit.BasePoints(piece).OrderBy(p => p.y).ToList();
            int step = Mathf.Max(1, basePoints.Count / MaxBasePoints);
            return basePoints.Where((_, i) => i % step == 0).ToList();
        }

        private static bool TraceDown(Vector3 point, GameObject piece, Dictionary<Collider, GameObject> owner,
            out RaycastHit nearest)
        {
            nearest = default;
            float best = float.MaxValue;
            var ray = new Ray(point + Vector3.up * ProbeAbove, Vector3.down);
            foreach (var hit in Physics.RaycastAll(ray, ProbeAbove + ProbeDepth))
            {
                if (!owner.TryGetValue(hit.collider, out var hitPiece) || hitPiece == piece) continue;
                if (hit.distance >= best) continue;
                best = hit.distance;
                nearest = hit;
            }
            return best < float.MaxValue;
        }
    }
}
