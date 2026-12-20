using System.IO;
using System.Linq;
using Game.Juice;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Gives each generated cat its one HatSpot (owner 2026-12-20: every hat is one standard size and is worn on every
    /// cat unchanged, so the spot is the only thing that differs). It is read off the skinned mesh's bind pose in the
    /// Head bone's space, never placed by hand: x/z at the bone, y at the highest vertex weighted at least half to Head
    /// within <see cref="CrownShare"/> of the head's half width of the bone (so the ears, which stand higher than the
    /// crown between them, do not lift the hat off the head).
    /// Rotation is the head's own; the spot's world scale is 1 in the cat's frame, so a hat made HAT_WIDTH (tools/blender/
    /// meshy/props.py) metres wide is that wide on the cat.
    /// </summary>
    public static class HatSpotBuilder
    {
        public const string SpotName = CatWardrobe.HatSpotName;
        private const string HeadBone = "Head";
        private const float HeadWeight = 0.5f;
        /// <summary>The crown is the central part of the head, out to this share of its half width in x and z.</summary>
        private const float CrownShare = 0.4f;

        /// <summary>Adds (or moves) the HatSpot under the model's Head bone; returns the head's width in the cat's metres.</summary>
        public static float Add(GameObject model, string skin)
        {
            var face = model.GetComponentInChildren<SkinnedMeshRenderer>()
                ?? throw new InvalidDataException($"{skin} has no skinned mesh");
            var head = face.bones.FirstOrDefault(b => b != null && b.name == HeadBone)
                ?? throw new InvalidDataException($"{skin} has no {HeadBone} bone");
            int headIndex = System.Array.IndexOf(face.bones, head);
            var mesh = face.sharedMesh;
            var vertices = mesh.vertices;
            var weights = mesh.boneWeights;
            var bindPose = mesh.bindposes[headIndex];

            var head3d = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i < vertices.Length; i++)
                if (WeightOn(weights[i], headIndex) >= HeadWeight) head3d.Add(bindPose.MultiplyPoint3x4(vertices[i]));
            float minX = float.MaxValue, maxX = float.MinValue, top = float.MinValue;
            foreach (var p in head3d)
            {
                minX = Mathf.Min(minX, p.x);
                maxX = Mathf.Max(maxX, p.x);
            }
            float crownReach = CrownShare * Mathf.Max(maxX, -minX);
            foreach (var p in head3d)
                if (Mathf.Abs(p.x) <= crownReach && Mathf.Abs(p.z) <= crownReach) top = Mathf.Max(top, p.y);
            if (top == float.MinValue) throw new InvalidDataException($"{skin}: no vertex is weighted to {HeadBone}");

            float scale = head.lossyScale.x;
            var spot = head.Find(SpotName) ?? new GameObject(SpotName).transform;
            spot.SetParent(head, false);
            spot.localPosition = new Vector3(0f, top, 0f);
            spot.localRotation = Quaternion.identity;
            spot.localScale = Vector3.one / scale; // cancels the bone's import scale (rig centimetres, the cat's scale)
            float width = (maxX - minX) * scale;
            Debug.Log($"[HatSpot] {skin}: head {width:F4} m wide, crown {top * scale:F4} m above the Head bone");
            return width;
        }

        private static float WeightOn(BoneWeight weight, int bone) =>
            (weight.boneIndex0 == bone ? weight.weight0 : 0f) + (weight.boneIndex1 == bone ? weight.weight1 : 0f) +
            (weight.boneIndex2 == bone ? weight.weight2 : 0f) + (weight.boneIndex3 == bone ? weight.weight3 : 0f);
    }
}
