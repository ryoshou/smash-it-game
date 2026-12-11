using System.Collections.Generic;
using Game.Levels;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>Building blocks for hand-written layouts: prop heights, keycap looks, rows, towers and bridges.</summary>
    internal static class LayoutKit
    {
        public const float Keycap = 0.15f;   // standing keycap height
        public const float Book = 0.26f;     // book height, lying flat
        public const float Mug = 0.35f;
        public const float Cup = 0.41f;      // paper cup with its lid
        public const float Plate = 0.06f;
        public const float Donut = 0.164f;   // the frosted looks (1, 2); the plain one (0) is 0.144, so it goes on top
        public const float MilkBottle = 0.422f;
        public const float Candle = 0.393f;
        public const float Hourglass = 0.4f;
        public const float PencilCup = 0.403f;
        public const float SodaCan = 0.3f;
        public const float Controller = 0.092f; // lying flat
        // Kitchen kinds (Kitchen spec §5, true to size against the mug)
        public const float DinnerPlate = 0.107f;
        public const float Bowl = 0.257f;
        public const float Teapot = 0.5f;
        public const float WineGlass = 0.5f;
        public const float JamJar = 0.35f;
        public const float KetchupBottle = 0.701f;
        public const float DrinkCan = 0.42f;
        public const float Apple = 0.219f;
        public const float Tomato = 0.233f;
        public const float Cheese = 0.261f;
        public const float Burger = 0.362f;
        public const float Cupcake = 0.25f;
        public const float Croissant = 0.175f;
        public const float Sandwich = 0.244f;
        // Rooms 6–8 kinds (rooms 6–8 spec §4); the baguette and bread lie lengthwise along z
        public const float Pie = 0.19f;
        public const float Baguette = 0.198f;
        public const float WaffleStack = 0.258f;
        public const float WineBottle = 1.0f;
        public const float Thermos = 0.849f;
        public const float PicnicBasket = 0.768f;
        public const float Bread = 0.429f;
        public const float Muffin = 0.25f;
        public const float Die = 0.18f;
        public const float Meeple = 0.298f;
        public const float Pawn = 0.292f;
        public const float Domino = 0.48f;      // standing on end
        public const float DominoThick = 0.066f;
        public const float BoardHouse = 0.24f;
        public const float Pumpkin = 0.367f;
        public const float JackOLantern = 0.607f;
        public const float Skull = 0.44f;
        public const float SkullCandle = 0.55f;
        public const float CandleTrio = 0.7f;
        public const float Lantern = 0.7f;
        // Rooms 9–12 kinds (rooms 9–12 spec §4), measured from the catalog
        public const float Mustard = 0.6f;
        public const float SpiceJar = 0.3f;
        public const float SoupBowl = 0.143f;
        public const float StockPot = 0.25f;
        public const float MenuCard = 0.5f;
        public const float DinerMeal = 0.524f;
        public const float Macaron = 0.144f;
        public const float CreamPuff = 0.236f;
        public const float Egg = 0.199f;
        public const float CookieTin = 0.296f;
        public const float FlourSack = 0.549f;
        public const float MixingBowl = 0.3f;
        public const float CinnamonRoll = 0.152f;
        public const float ToyBlock = 0.25f;
        public const float GemDie = 0.2f;
        public const float Pillow = 0.16f;
        public const float Parcel = 0.225f;
        public const float Crate = 0.242f;     // the potato crate (variant 1); the plain one (0) is shorter, so it goes on top
        public const float Carrot = 0.5f;
        public const float Onion = 0.3f;
        public const float Potato = 0.264f;
        public const float Lettuce = 0.32f;
        public const float Grapes = 0.292f;
        public const float Cooler = 0.361f;
        public const float Pitch = 0.16f;    // 1u keycap spacing (0.15 + a gap)
        public const float WidePitch = 0.32f; // 2u keycap spacing (0.31 + a gap)
        public const float DeckDepth = 0.065f; // half the spacing of a two-spacebar deck

        public enum Look { Cream, Pink, Sky }

        public static PropPlacement Cap(PropKind kind, float x, float y, float z, Look look, float yaw = 0f) =>
            Prop(kind, x, y, z, (int)look, yaw);

        public static PropPlacement Prop(PropKind kind, float x, float y, float z, int variant = 0, float yaw = 0f) =>
            new PropPlacement { kind = kind, basePosition = new Vector3(x, y, z), variant = variant, yawDegrees = yaw, isTarget = true };

        /// <summary>The same placement on the raised back desk (position relative to its top centre).</summary>
        public static PropPlacement OnBack(PropPlacement placement)
        {
            placement.desk = LevelDef.BackDesk;
            return placement;
        }

        /// <summary>count keycaps side by side along x, centred on centreX, looks cycling from the row's index.</summary>
        public static IEnumerable<PropPlacement> Row(PropKind kind, int count, float centreX, float pitch, float y, float z, int lookOffset = 0)
        {
            for (int i = 0; i < count; i++)
                yield return Cap(kind, centreX + (i - (count - 1) / 2f) * pitch, y, z, (Look)((i + lookOffset) % 3));
        }

        /// <summary>A rows × columns keycap wall (1u), bottom row on y0.</summary>
        public static IEnumerable<PropPlacement> Wall(int columns, int rows, float centreX, float z, float y0 = 0f)
        {
            for (int row = 0; row < rows; row++)
                foreach (var cap in Row(PropKind.Keycap1u, columns, centreX, Pitch, y0 + row * Keycap, z, row))
                    yield return cap;
        }

        /// <summary>A stack of the same kind, each resting on the one below.</summary>
        public static IEnumerable<PropPlacement> Tower(PropKind kind, int count, float height, float x, float z, float y0 = 0f)
        {
            for (int i = 0; i < count; i++) yield return Prop(kind, x, y0 + i * height, z, i % 3);
        }

        /// <summary>A donut stack: frosted looks alternating, the shorter plain one on top.</summary>
        public static IEnumerable<PropPlacement> DonutStack(int count, float x, float z, float y0 = 0f)
        {
            for (int i = 0; i < count; i++)
                yield return Prop(PropKind.Donut, x, y0 + i * Donut, z, i == count - 1 ? 0 : 1 + i % 2);
        }

        /// <summary>Two spacebars side by side (a deck deep enough to stand a cup on), resting at height y.</summary>
        public static IEnumerable<PropPlacement> Bridge(float x, float y, float z)
        {
            yield return Cap(PropKind.KeycapSpace, x, y, z - DeckDepth, Look.Cream);
            yield return Cap(PropKind.KeycapSpace, x, y, z + DeckDepth, Look.Sky);
        }
    }
}
