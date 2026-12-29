using System.Collections.Generic;
using System.Linq;
using Game.Levels;
using UnityEngine;
using static Game.Editor.LayoutKit;

namespace Game.Editor
{
    /// <summary>
    /// Room 6 (Garden) layouts, levels 126–137 (rooms 6–8 spec §5): the pie and muffin arrive at 126, bread at 128, the
    /// baguette at 131, waffles at 132, the thermos at 136. Pies and waffles stack like plates with muffins on top; loaves
    /// hold up baguette bridges. Feasts (127, 133) heap the treats; every 5th level is Hard. Every prop is a target.
    /// </summary>
    internal static partial class Room6Layouts
    {
        // Three muffins on a 0.70 pie (or a basket's top), as offsets from its centre.
        private static readonly Vector2[] ThreeOnPie = { new Vector2(-0.16f, -0.1f), new Vector2(0.16f, -0.1f), new Vector2(0f, 0.17f) };
        private static readonly Vector2[] OneOnTop = { Vector2.zero };

        internal static PropPlacement Treat(PropKind kind, float x, float z, float y = 0f, int variant = 0, float yaw = 0f) =>
            Prop(kind, x, y, z, variant, yaw);

        /// <summary>A tower of pies (looks alternating), count high.</summary>
        internal static IEnumerable<PropPlacement> Pies(int count, float x, float z, float y0 = 0f) =>
            Enumerable.Range(0, count).Select(i => Treat(PropKind.Pie, x, z, y0 + i * Pie, i % 2));

        internal static IEnumerable<PropPlacement> Waffles(int count, float x, float z, float y0 = 0f) =>
            Enumerable.Range(0, count).Select(i => Treat(PropKind.WaffleStack, x, z, y0 + i * WaffleStack));

        /// <summary>Small things on top of something at height y (spots as offsets from its centre).</summary>
        internal static IEnumerable<PropPlacement> On(PropKind kind, float x, float z, float y, IEnumerable<Vector2> spots) =>
            spots.Select((s, i) => Treat(kind, x + s.x, z + s.y, y, i % 3));

        /// <summary>A pie tower crowned with two muffins in front and a pink cupcake behind (a splash of colour).</summary>
        internal static IEnumerable<PropPlacement> MuffinPies(int count, float x, float z) =>
            Pies(count, x, z).Concat(On(PropKind.Muffin, x, z, count * Pie, ThreeOnPie.Take(2)))
                .Append(Treat(PropKind.Cupcake, x + ThreeOnPie[2].x, z + ThreeOnPie[2].y, count * Pie));

        /// <summary>
        /// A two-waffle tower carrying a pie, things on the pie over the tower. (It was a baguette across two loaves, but
        /// neither has a flat top to carry anything, honest-stacks spec §1; a pie across two waffle towers wobbled.)
        /// </summary>
        internal static IEnumerable<PropPlacement> PieBridge(float x, float z, PropKind topping, int toppings) =>
            Waffles(2, x, z).Append(Treat(PropKind.Pie, x, z, 2f * WaffleStack))
                .Concat(On(topping, x, z, 2f * WaffleStack + Pie, ThreeOnPie.Take(toppings)));

        internal static IEnumerable<PropPlacement> Row(PropKind kind, float z, params float[] xs) =>
            xs.Select((x, i) => Treat(kind, x, z, 0f, i % 3));

        /// <summary>New: the pie and the muffin. Two pies heaped with muffins at the back, two muffins in front.</summary>
        public static PropPlacement[] MuffinPies() =>
            MuffinPies(1, -0.55f, 0.3f).Concat(MuffinPies(1, 0.55f, 0.3f))
                .Concat(Row(PropKind.Muffin, -0.3f, -0.3f, 0.3f)).ToArray();

        /// <summary>Feast: the bake sale. Three pie towers crowned with muffins, cupcakes in the corners, muffins down the front.</summary>
        public static PropPlacement[] BakeSale() =>
            MuffinPies(2, -0.64f, -0.3f).Concat(MuffinPies(2, 0.64f, -0.3f)).Concat(MuffinPies(3, 0f, 0.4f))
                .Concat(Row(PropKind.Cupcake, 0.58f, -0.82f, 0.82f)).Concat(Row(PropKind.Cupcake, 0.2f, -0.84f, 0.84f))
                .Concat(Row(PropKind.Muffin, -0.62f, -0.14f, 0.14f))
                .Concat(Row(PropKind.Muffin, -0.3f, 0f))
                .Concat(Row(PropKind.Muffin, 0.55f, -0.5f, 0.5f)).ToArray();

        /// <summary>New: the bread loaf. Four loaves in a row; two pies in front, each carrying two muffins.</summary>
        public static PropPlacement[] LoafRow() =>
            new[] { -0.72f, -0.24f, 0.24f, 0.72f }.Select(x => Treat(PropKind.Bread, x, 0.36f))
                .Concat(new[] { -0.5f, 0.5f }.SelectMany(x => Pies(1, x, -0.35f).Concat(On(PropKind.Muffin, x, -0.35f, Pie, ThreeOnPie.Take(2)))))
                .ToArray();

        /// <summary>Muffins along the back desk; pie towers at the sides of the main desk, two loaves in front.</summary>
        public static PropPlacement[] MuffinsOnTheBackDesk() =>
            Row(PropKind.Muffin, 0f, -0.42f, -0.14f, 0.14f, 0.42f).Select(OnBack)
                .Concat(Pies(3, -0.64f, 0.4f)).Concat(Pies(3, 0.64f, 0.4f))
                .Concat(Row(PropKind.Bread, -0.32f, -0.25f, 0.25f)).ToArray();

        /// <summary>Hard: two tall pie towers with muffins, behind a wall of loaves laid crosswise.</summary>
        public static PropPlacement[] PieFortress() =>
            MuffinPies(3, -0.45f, 0.38f).Concat(MuffinPies(3, 0.45f, 0.38f))
                .Concat(new[] { -0.64f, 0.64f }.Select(x => Treat(PropKind.Bread, x, -0.2f, 0f, 0, 90f)))
                .Concat(Row(PropKind.Muffin, -0.15f, -0.14f, 0.14f))
                .Concat(Row(PropKind.Cupcake, -0.62f, -0.85f, 0.85f)).ToArray();

        /// <summary>
        /// New: the baguette. Baguettes lying at the sides with cupcakes beside them; a three-pie tower with muffins on it at
        /// the back (waffles don't arrive until the next level, so no pie bridge yet).
        /// </summary>
        public static PropPlacement[] BaguetteBridge() =>
            Pies(3, 0f, 0.35f).Concat(On(PropKind.Muffin, 0f, 0.35f, 3 * Pie, ThreeOnPie))
                .Concat(new[] { -0.82f, 0.82f }.SelectMany(x => new[] { Treat(PropKind.Baguette, x, 0f), Treat(PropKind.Cupcake, 0.67f * x, -0.15f) }))
                .Concat(Row(PropKind.Croissant, -0.4f, -0.3f, 0.3f)).ToArray();

        /// <summary>New: the waffles. Three waffle towers with a muffin on each, two short ones in front.</summary>
        public static PropPlacement[] WaffleTowers() =>
            new[] { -0.6f, 0f, 0.6f }.SelectMany(x => Waffles(3, x, 0.3f).Append(Treat(PropKind.Muffin, x, 0.3f, 3 * WaffleStack)))
                .Concat(Waffles(1, -0.3f, -0.35f)).Concat(Waffles(1, 0.3f, -0.35f)).ToArray();

        /// <summary>Feast: brunch. Waffle towers with muffins, croissants and cupcakes between, pies with muffins at the back.</summary>
        public static PropPlacement[] Brunch() =>
            new[] { -0.72f, -0.24f, 0.24f, 0.72f }.SelectMany(x => Waffles(2, x, -0.37f).Append(Treat(PropKind.Muffin, x, -0.37f, 2 * WaffleStack)))
                .Concat(MuffinPies(1, -0.55f, 0.405f)).Concat(MuffinPies(1, 0.55f, 0.405f))
                .Concat(Row(PropKind.Croissant, -0.055f, -0.75f, -0.25f, 0.25f, 0.75f))
                .Concat(Row(PropKind.Cupcake, 0.62f, -0.1f, 0.1f))
                .Concat(Row(PropKind.Cupcake, -0.66f, -0.48f, 0f, 0.48f)).ToArray();

        /// <summary>Waffles and muffins on the back desk; baguettes lying crosswise at the sides with croissants before them.</summary>
        public static PropPlacement[] WafflesOnTheBackDesk() =>
            new[] { -0.4f, 0f, 0.4f }.SelectMany(x => new[] { Treat(PropKind.WaffleStack, x, 0f), Treat(PropKind.Muffin, x, 0f, WaffleStack) })
                .Select(OnBack)
                .Concat(new[] { -0.52f, 0.52f }.SelectMany(x => new[]
                {
                    Treat(PropKind.Baguette, x, 0.3f, 0f, 0, 90f),
                    Treat(PropKind.Croissant, x - 0.22f, 0f), Treat(PropKind.Croissant, x + 0.22f, 0f),
                }))
                .Concat(Row(PropKind.Muffin, -0.35f, -0.2f, 0.2f)).ToArray();

        /// <summary>Hard: a wall of waffle towers, each topped with a loaf laid crosswise; muffins hiding behind it.</summary>
        public static PropPlacement[] BreadWall() =>
            new[] { -0.4f, 0.4f }.SelectMany(x => Waffles(2, x, -0.05f).Append(Treat(PropKind.Bread, x, -0.05f, 2f * WaffleStack, 0, 90f)))
                .Concat(Row(PropKind.Muffin, 0.48f, -0.6f, -0.2f, 0.2f, 0.6f))
                .Concat(Row(PropKind.Muffin, -0.55f, -0.85f, 0.85f)).ToArray();

        /// <summary>New: the thermos. Three thermoses at the back; two pies of muffins in front of them.</summary>
        public static PropPlacement[] Thermoses() =>
            Row(PropKind.Thermos, 0.45f, -0.66f, 0f, 0.66f)
                .Concat(MuffinPies(1, -0.5f, -0.3f)).Concat(MuffinPies(1, 0.5f, -0.3f)).ToArray();

        /// <summary>The picnic rows: thermoses at the sides, a pie bridge, waffles and muffins in front.</summary>
        public static PropPlacement[] PicnicRows() =>
            Row(PropKind.Thermos, 0.45f, -0.78f, 0.78f)
                .Concat(PieBridge(0f, 0.4f, PropKind.Muffin, 2))
                .Concat(Waffles(2, -0.48f, -0.3f)).Concat(Waffles(2, 0.48f, -0.3f))
                .Concat(Row(PropKind.Muffin, -0.35f, -0.14f, 0.14f)).ToArray();
    }
}
