using System.Linq;
using Game.Levels;
using static Game.Editor.MoreLayoutKit;

namespace Game.Editor
{
    /// <summary>
    /// Bonus set Birthday Bash layouts (bonus sets spec): gift boxes stack (bows trimmed, flat tops), cakes take a tier on
    /// top, cups, hats and piñatas stand on the desk or on a flat top and nothing stands on them. Easy to Hard; the finale
    /// is a tall gift-box tower crowned with cake tiers. Every prop is a target.
    /// </summary>
    internal static class BirthdayBashLayouts
    {
        // Heights as built by tools/blender/meshy/props.py (each prop is scaled to its row's height).
        public const float GiftBox = 0.22f;
        public const float GiftBoxTall = 0.40f;
        public const float CakeBig = 0.22f;
        public const float CakeSmall = 0.16f;
        private const float GiftPitch = 0.25f; // gifts are 0.22 across: a gift on two below rests on both

        private const PropKind Gift = PropKind.GiftBoxSmall;
        private const PropKind Tall = PropKind.GiftBoxTall;
        private const PropKind Cake = PropKind.CakeBig;
        private const PropKind Tier = PropKind.CakeSmall;
        private const PropKind Cup = PropKind.PartyCup;
        private const PropKind Hat = PropKind.PartyHat;
        private const PropKind Pinata = PropKind.Pinata;

        /// <summary>L1: a row of gifts, party cups in front.</summary>
        public static PropPlacement[] Presents() =>
            Row(Gift, 0.3f, -0.6f, -0.3f, 0f, 0.3f, 0.6f)
                .Concat(Row(Cup, -0.25f, -0.45f, 0f, 0.45f)).ToArray();

        /// <summary>L2: two cakes, a little cake on each, party hats in front.</summary>
        public static PropPlacement[] Cakes() =>
            Row(Cake, 0.3f, -0.45f, 0.45f)
                .Concat(RowOn(Tier, CakeBig, 0.3f, -0.45f, 0.45f))
                .Concat(Row(Hat, -0.25f, -0.6f, 0f, 0.6f)).ToArray();

        /// <summary>L3: three towers of two gifts, a hat on each, cups between.</summary>
        public static PropPlacement[] GiftTowers() =>
            new[] { -0.6f, 0f, 0.6f }.SelectMany(x => Stack(Gift, GiftBox, 2, x, 0.3f))
                .Concat(RowOn(Hat, 2 * GiftBox, 0.3f, -0.6f, 0f, 0.6f))
                .Concat(Row(Cup, -0.2f, -0.3f, 0.3f)).ToArray();

        /// <summary>L4: the piñatas arrive: three stars at the back, tall gifts and cups in front.</summary>
        public static PropPlacement[] Pinatas() =>
            Row(Pinata, 0.4f, -0.55f, 0f, 0.55f)
                .Concat(Row(Tall, -0.05f, -0.75f, -0.25f, 0.25f, 0.75f))
                .Concat(Row(Cup, -0.4f, -0.5f, 0.5f)).ToArray();

        /// <summary>L5: the party table: a tiered cake in the middle, gifts and hats around it.</summary>
        public static PropPlacement[] PartyTable() =>
            new[] { P(Cake, 0f, 0.25f), P(Tier, 0f, 0.25f, CakeBig) }
                .Concat(Stack(Gift, GiftBox, 2, -0.65f, 0.3f)).Concat(Stack(Gift, GiftBox, 2, 0.65f, 0.3f))
                .Concat(Row(Hat, -0.3f, -0.5f, 0f, 0.5f))
                .Concat(Row(Cup, -0.3f, -0.8f, 0.8f)).ToArray();

        /// <summary>L6: tall, slim gifts in a row like dominoes, little gifts at the ends, a piñata behind.</summary>
        public static PropPlacement[] TallGifts() =>
            Row(Tall, 0.1f, -0.6f, -0.3f, 0f, 0.3f, 0.6f)
                .Concat(Row(Gift, 0.1f, -0.85f, 0.85f))
                .Append(P(Pinata, 0f, 0.5f))
                .Concat(Row(Cup, -0.35f, -0.45f, 0.45f)).ToArray();

        /// <summary>L7: a wall of gifts two high, cakes at its ends, hats in front.</summary>
        public static PropPlacement[] GiftWall() =>
            Wall(Gift, GiftBox, GiftPitch, 3, 2, 0f, 0.3f)
                .Concat(Row(Cake, 0.3f, -0.7f, 0.7f))
                .Concat(Row(Hat, -0.2f, -0.45f, 0f, 0.45f)).ToArray();

        /// <summary>L8 (Hard): a gift pyramid with a party hat on top, piñatas at the sides.</summary>
        public static PropPlacement[] GiftPyramid() =>
            Pyramid(Gift, GiftBox, GiftPitch, 3, 0f, 0.3f)
                .Append(P(Hat, 0f, 0.3f, 3 * GiftBox))
                .Concat(Row(Pinata, 0.3f, -0.75f, 0.75f))
                .Concat(Row(Cup, -0.3f, -0.3f, 0.3f)).ToArray();

        /// <summary>L9 (Hard): two tiered cakes, a tower of three gifts between, hats and cups in front.</summary>
        public static PropPlacement[] CakeTowers() =>
            new[] { -0.5f, 0.5f }.SelectMany(x => new[] { P(Cake, x, 0.3f), P(Tier, x, 0.3f, CakeBig) })
                .Concat(Stack(Gift, GiftBox, 3, 0f, 0.3f))
                .Concat(Row(Hat, -0.25f, -0.4f, 0.4f))
                .Concat(Row(Cup, -0.3f, -0.8f, 0.8f)).ToArray();

        /// <summary>L10 (Hard finale): the birthday tower, a block of six gifts crowned with a big cake and a little one;
        /// gift stacks flank it, piñatas and hats in front. Knock the base and the whole tower comes down in one chain.</summary>
        public static PropPlacement[] BirthdayTower() =>
            Wall(Gift, GiftBox, GiftPitch - 0.02f, 2, 3, 0f, 0.3f)
                .Append(P(Cake, 0f, 0.3f, 3 * GiftBox)).Append(P(Tier, 0f, 0.3f, 3 * GiftBox + CakeBig))
                .Concat(new[] { -0.62f, 0.62f }.SelectMany(x => Stack(Gift, GiftBox, 2, x, 0.3f)))
                .Concat(Row(Pinata, -0.3f, -0.45f, 0.45f))
                .Concat(Row(Hat, -0.35f, -0.85f, 0f, 0.85f)).ToArray();
    }
}
