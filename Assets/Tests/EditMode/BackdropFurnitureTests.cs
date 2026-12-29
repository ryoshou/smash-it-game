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
    /// Backdrop furniture stands the way a person would put it: a couch at the back wall faces the room, a standing
    /// lamp has the floor to itself, and a flag shows the player its cloth, not its edge.
    /// </summary>
    public sealed class BackdropFurnitureTests
    {
        private const float BackrestShare = 0.15f; // the top slice of a couch is its backrest and arms
        private const string Couch = "couch";
        private const string StandingLamp = "lamp_standing";
        private const string Flag = "flag_";
        private const string RoomShell = "RoomShell";

        private static readonly string[] CouchBackdrops = { GameNightBuilder.BackdropPath };
        private static readonly string[] LampBackdrops = { GameNightBuilder.BackdropPath };
        private static readonly string[] FlagBackdrops = { GameNightBuilder.BackdropPath, ToyRoomBuilder.BackdropPath };

        [TestCaseSource(nameof(CouchBackdrops))]
        public void Couch_FacesTheRoom(string backdropPath)
        {
            foreach (var couch in Named(Pieces(backdropPath), Couch))
            {
                var bounds = RoomKit.WorldBounds(couch);
                float backrestFrom = bounds.max.y - bounds.size.y * BackrestShare;

                float backrestZ = Vertices(couch).Where(v => v.y > backrestFrom).Average(v => v.z);

                Assert.Greater(backrestZ, bounds.center.z, $"{couch.name}'s backrest is on the player's side: it faces the wall");
            }
        }

        [TestCaseSource(nameof(LampBackdrops))]
        public void StandingLamp_GoesThroughNoFurniture(string backdropPath)
        {
            var pieces = Pieces(backdropPath);
            foreach (var lamp in Named(pieces, StandingLamp))
            foreach (var other in pieces.Where(p => p != lamp))
            {
                var furniture = RoomKit.WorldBounds(other);
                var footAndPole = Enclosing(Vertices(lamp).Where(v => v.y < furniture.max.y));

                Assert.IsFalse(footAndPole.Intersects(furniture), $"{lamp.name} stands inside {other.name}");
            }
        }

        [TestCaseSource(nameof(FlagBackdrops))]
        public void Flags_ShowTheirClothToThePlayer(string backdropPath)
        {
            foreach (var flag in Named(Pieces(backdropPath), Flag))
            {
                var size = RoomKit.WorldBounds(flag).size;

                Assert.Greater(size.x, size.z, $"{flag.name} is edge-on: the player sees only its pole");
            }
        }

        private static List<GameObject> Pieces(string backdropPath)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(backdropPath));
            return root.transform.Cast<Transform>().Select(t => t.gameObject)
                .Where(g => g.GetComponentInChildren<MeshFilter>() != null && !g.name.StartsWith(RoomShell)).ToList();
        }

        /// <summary>The pieces of that kind; a room that lost all of them would make its check pass empty, so it fails.</summary>
        private static List<GameObject> Named(List<GameObject> pieces, string prefix)
        {
            var found = pieces.Where(p => p.name.StartsWith(prefix)).ToList();
            Assert.IsNotEmpty(found, $"no {prefix} in this backdrop");
            return found;
        }

        private static List<Vector3> Vertices(GameObject piece) =>
            piece.GetComponentsInChildren<MeshFilter>()
                .SelectMany(f => f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v))).ToList();

        private static Bounds Enclosing(IEnumerable<Vector3> points)
        {
            var list = points.ToList();
            var bounds = new Bounds(list[0], Vector3.zero);
            foreach (var p in list) bounds.Encapsulate(p);
            return bounds;
        }
    }
}
