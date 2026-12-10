using System.Linq;
using Game.Levels;
using static Game.Editor.LayoutKit;
using static Game.Editor.MoreLayoutKit;

namespace Game.Editor
{
    /// <summary>Room 10 (Bakery) layouts, levels 239–250: the flour sack arrives at 241; a feast at 246; the finale at 250.</summary>
    internal static partial class Room10Layouts
    {
        /// <summary>Cinnamon rolls along the back desk; egg-topped tins at the main desk's sides, macarons between.</summary>
        public static PropPlacement[] RollsOnTheBackDesk() =>
            Row(PropKind.CinnamonRoll, 0f, -0.45f, -0.15f, 0.15f, 0.45f).Select(OnBack)
                .Concat(new[] { -0.72f, 0.72f }.SelectMany(x => new[] { P(PropKind.CookieTin, x, 0.3f), P(PropKind.Egg, x, 0.3f, CookieTin) }))
                .Concat(Row(PropKind.Macaron, -0.2f, -0.3f, 0f, 0.3f)).ToArray();

        /// <summary>Hard: the tin pyramid, a macaron on its peak, puffs and eggs in front.</summary>
        public static PropPlacement[] TinPyramid() =>
            Pyramid(PropKind.CookieTin, CookieTin, TinPitch, 3, 0f, 0.3f)
                .Append(P(PropKind.Macaron, 0f, 0.3f, 3 * CookieTin))
                .Concat(Row(PropKind.CreamPuff, -0.3f, -0.7f, 0.7f))
                .Concat(Row(PropKind.Egg, -0.3f, -0.2f, 0.2f)).ToArray();

        /// <summary>New: the flour sack. Three sacks along the back, eggs and cinnamon rolls in front.</summary>
        public static PropPlacement[] FlourSacks() =>
            Row(PropKind.FlourSack, 0.35f, -0.55f, 0f, 0.55f)
                .Concat(Row(PropKind.Egg, -0.05f, -0.75f, -0.27f, 0.27f, 0.75f))
                .Concat(Row(PropKind.CinnamonRoll, -0.4f, -0.4f, 0f, 0.4f)).ToArray();

        /// <summary>Flour sacks guarding the front; mixing bowls and an egg behind, muffins and macarons around.</summary>
        public static PropPlacement[] SacksOnGuard() =>
            Row(PropKind.FlourSack, -0.1f, -0.6f, 0.6f)
                .Concat(Row(PropKind.MixingBowl, 0.35f, -0.5f, 0.5f))
                .Append(P(PropKind.Egg, 0f, 0.35f))
                .Concat(Row(PropKind.Muffin, -0.45f, -0.3f, 0f, 0.3f))
                .Concat(Row(PropKind.Macaron, -0.5f, -0.85f, 0.85f)).ToArray();

        /// <summary>Macarons along the back desk; flour sacks at the main desk's sides, eggs and rolls between.</summary>
        public static PropPlacement[] SacksBesideTheBackDesk() =>
            Row(PropKind.Macaron, 0f, -0.45f, -0.27f, -0.09f, 0.09f, 0.27f, 0.45f).Select(OnBack)
                .Concat(Row(PropKind.FlourSack, 0.3f, -0.78f, 0.78f))
                .Concat(Row(PropKind.Egg, -0.1f, -0.3f, -0.1f, 0.1f, 0.3f))
                .Concat(Row(PropKind.CinnamonRoll, -0.45f, -0.5f, 0.5f)).ToArray();

        /// <summary>The bread board: muffin-topped loaves, a baguette, a cinnamon roll, eggs and macarons.</summary>
        public static PropPlacement[] BreadBoard() =>
            new[] { -0.5f, 0.5f }.SelectMany(x => new[] { P(PropKind.Bread, x, 0.3f), P(PropKind.Muffin, x, 0.3f, Bread) })
                .Append(P(PropKind.CinnamonRoll, 0f, 0.3f))
                .Append(P(PropKind.Baguette, 0f, -0.2f, yaw: 90f))
                .Concat(Row(PropKind.Egg, -0.5f, -0.4f, 0.4f))
                .Concat(Row(PropKind.Macaron, -0.5f, -0.8f, 0.8f)).ToArray();

        /// <summary>Hard: the wedding cake, a waffle tower crowned with a cupcake between puff-topped tin towers.</summary>
        public static PropPlacement[] WeddingCake() =>
            Stack(PropKind.WaffleStack, WaffleStack, 3, 0f, 0.3f).Append(P(PropKind.Cupcake, 0f, 0.3f, 3 * WaffleStack))
                .Concat(new[] { -0.6f, 0.6f }.SelectMany(x => Stack(PropKind.CookieTin, CookieTin, 2, x, 0.3f)
                    .Append(P(PropKind.CreamPuff, x, 0.3f, 2 * CookieTin))))
                .Concat(Row(PropKind.Macaron, -0.3f, -0.3f, 0f, 0.3f)).ToArray();

        /// <summary>Feast: the bake sale, a two-high macaron wall, puffs, rolls and eggs in rows before it.</summary>
        public static PropPlacement[] BakeSale() =>
            Wall(PropKind.Macaron, Macaron, MacaronPitch, 8, 2, 0f, 0.45f)
                .Concat(Row(PropKind.CreamPuff, 0.1f, -0.7f, -0.42f, -0.14f, 0.14f, 0.42f, 0.7f))
                .Concat(Row(PropKind.CinnamonRoll, -0.25f, -0.75f, -0.45f, -0.15f, 0.15f, 0.45f, 0.75f))
                .Concat(Row(PropKind.Egg, -0.55f, -0.4f, -0.13f, 0.13f, 0.4f)).ToArray();

        /// <summary>Cupcakes along the back desk; mixing bowls at the main desk's sides, puffs and eggs between.</summary>
        public static PropPlacement[] CupcakesOnTheBackDesk() =>
            Row(PropKind.Cupcake, 0f, -0.45f, -0.15f, 0.15f, 0.45f).Select(OnBack)
                .Concat(Row(PropKind.MixingBowl, 0.3f, -0.7f, 0.7f))
                .Concat(Row(PropKind.CreamPuff, -0.15f, -0.3f, 0.3f))
                .Concat(Row(PropKind.Egg, -0.45f, -0.6f, 0f, 0.6f)).ToArray();

        /// <summary>Three mixing bowls, a line of eggs, flour sacks at the front corners.</summary>
        public static PropPlacement[] EggsAndBowls() =>
            Row(PropKind.MixingBowl, 0.3f, -0.6f, 0f, 0.6f)
                .Concat(Row(PropKind.Egg, -0.1f, -0.66f, -0.44f, -0.22f, 0f, 0.22f, 0.44f, 0.66f))
                .Concat(Row(PropKind.FlourSack, -0.45f, -0.8f, 0.8f)).ToArray();

        /// <summary>Everything in the case: a tin tower, a puff pyramid, a roll stack, eggs, donuts and macarons.</summary>
        public static PropPlacement[] EverythingInTheCase() =>
            Stack(PropKind.CookieTin, CookieTin, 2, -0.6f, 0.35f).Append(P(PropKind.Macaron, -0.6f, 0.35f, 2 * CookieTin))
                .Concat(Pyramid(PropKind.CreamPuff, CreamPuff, PuffPitch, 2, 0f, 0.35f))
                .Concat(Stack(PropKind.CinnamonRoll, CinnamonRoll, 3, 0.6f, 0.35f))
                .Concat(Row(PropKind.Egg, 0f, -0.3f, 0.3f))
                .Concat(Row(PropKind.Donut, -0.35f, -0.7f, 0.7f))
                .Concat(Row(PropKind.Macaron, -0.35f, -0.25f, 0f, 0.25f)).ToArray();

        /// <summary>Hard finale: macarons along the back desk; puff-topped tin towers at the sides, rolls and eggs before it.</summary>
        public static PropPlacement[] BakeryFinale() =>
            Row(PropKind.Macaron, 0f, -0.45f, -0.27f, -0.09f, 0.09f, 0.27f, 0.45f).Select(OnBack)
                .Concat(new[] { -0.75f, 0.75f }.SelectMany(x => Stack(PropKind.CookieTin, CookieTin, 2, x, 0.3f)
                    .Append(P(PropKind.CreamPuff, x, 0.3f, 2 * CookieTin))))
                .Concat(Row(PropKind.CinnamonRoll, 0.3f, -0.3f, 0f, 0.3f))
                .Concat(Row(PropKind.Egg, -0.2f, -0.4f, 0f, 0.4f)).ToArray();
    }
}
