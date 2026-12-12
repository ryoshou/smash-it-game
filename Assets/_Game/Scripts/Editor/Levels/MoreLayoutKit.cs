using System.Collections.Generic;
using System.Linq;
using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Building blocks shared by rooms 9–12's layouts: single props, rows, stacks, pyramids and walls of one kind, their
    /// looks cycling through every variant the catalog has for that kind.
    /// </summary>
    internal static class MoreLayoutKit
    {
        private static PropCatalog catalog;

        private static int Variants(PropKind kind)
        {
            catalog ??= AssetDatabase.LoadAssetAtPath<PropCatalog>(PrototypeAssetBuilder.CatalogPath);
            int count = catalog != null ? catalog.Get(kind).variants.Length : 1;
            return count > 0 ? count : 1;
        }

        /// <summary>One prop at (x, y, z) on the main desk, its look picked by `look` (wrapped to the kind's variants).</summary>
        public static PropPlacement P(PropKind kind, float x, float z, float y = 0f, int look = 0, float yaw = 0f) =>
            LayoutKit.Prop(kind, x, y, z, look % Variants(kind), yaw);

        /// <summary>One of each x along a row at depth z, looks cycling.</summary>
        public static IEnumerable<PropPlacement> Row(PropKind kind, float z, params float[] xs) =>
            xs.Select((x, i) => P(kind, x, z, 0f, i));

        /// <summary>The same row standing on things `y` tall.</summary>
        public static IEnumerable<PropPlacement> RowOn(PropKind kind, float y, float z, params float[] xs) =>
            xs.Select((x, i) => P(kind, x, z, y, i));

        /// <summary>A stack of `count`, each resting on the one below.</summary>
        public static IEnumerable<PropPlacement> Stack(PropKind kind, float height, int count, float x, float z, float y0 = 0f) =>
            Enumerable.Range(0, count).Select(i => P(kind, x, z, y0 + i * height, i));

        /// <summary>A pyramid: rows of count, count-1, ... 1 across x, each row resting on the one below.</summary>
        public static IEnumerable<PropPlacement> Pyramid(PropKind kind, float height, float pitch, int count, float x, float z, float y0 = 0f)
        {
            for (int row = 0; row < count; row++)
                for (int i = 0; i < count - row; i++)
                    yield return P(kind, x + (i - (count - 1 - row) / 2f) * pitch, z, y0 + row * height, i + row);
        }

        /// <summary>
        /// What was a pyramid of round things (cream puffs, onions, potatoes), made honest (honest-stacks spec §1): round
        /// things never rest on each other, so the pyramid's top stands on a plinth of count-1 flat things (`plinth`, each
        /// `plinthHeight` tall, look `plinthLook`) behind a front row of count(count-1)/2 on the desk. Same round count + plinth
        /// as the old pyramid's count(count+1)/2 props.
        /// </summary>
        public static IEnumerable<PropPlacement> RoundPyramid(PropKind kind, float pitch, int count, float x, float z,
            PropKind plinth, float plinthHeight, int plinthLook = 0)
        {
            int front = count * (count - 1) / 2;
            float towerZ = System.Math.Min(z + RoundPyramidDepth / 2f, RoundPyramidBackLimit);
            float frontZ = towerZ - RoundPyramidDepth;
            for (int i = 0; i < front; i++) yield return P(kind, x + (i - (front - 1) / 2f) * pitch, frontZ, 0f, i);
            for (int i = 0; i < count - 1; i++) yield return P(plinth, x, towerZ, i * plinthHeight, plinthLook);
            yield return P(kind, x, towerZ, (count - 1) * plinthHeight, count);
        }

        private const float RoundPyramidDepth = 0.45f;     // front row to plinth, centre to centre
        private const float RoundPyramidBackLimit = 0.5f;  // a 0.5 m crate's plinth still stays on the desk

        /// <summary>A wall `columns` wide and `rows` high, centred on x.</summary>
        public static IEnumerable<PropPlacement> Wall(PropKind kind, float height, float pitch, int columns, int rows, float x, float z)
        {
            for (int row = 0; row < rows; row++)
                for (int i = 0; i < columns; i++)
                    yield return P(kind, x + (i - (columns - 1) / 2f) * pitch, z, row * height, i + row);
        }

        /// <summary>A line one behind another along z (menus and dominoes topple into each other).</summary>
        public static IEnumerable<PropPlacement> Chain(PropKind kind, float x, params float[] zs) =>
            zs.Select((z, i) => P(kind, x, z, 0f, i));
    }
}
