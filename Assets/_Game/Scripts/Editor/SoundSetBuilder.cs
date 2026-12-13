using System.Collections.Generic;
using System.IO;
using Game.Audio;
using Game.Juice;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Writes the per-material sound sets from the imported CC0 clips, puts them in PropFeelLibrary, and points the
    /// twang/win/lose/ui presets at recorded clips (pull and target-cleared keep the synth). Safe to re-run.
    /// </summary>
    public static class SoundSetBuilder
    {
        public const string SetsFolder = PrototypeAssetBuilder.ConfigFolder + "/SoundSets";
        private const string Sfx = "Assets/_Game/Audio/Sfx/";
        private const string Kenney = Sfx + "KenneyInterface/";
        private const string Breaking = Sfx + "BreakingFalling/bfh1_";
        private const string Pops = Sfx + "Pops/";
        private const string Splats = Sfx + "Splats/"; // food (Kitchen spec §6)

        [MenuItem("Smash/Build Sound Sets")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(SetsFolder);
            var keycapHit = Set("Hit_Keycap", 0.6f, Kenney + "click_001.ogg", Kenney + "click_002.ogg", Kenney + "click_003.ogg", Kenney + "click_004.ogg");
            var mugHit = Set("Hit_Mug", 0.7f, Breaking + "glass_hit_01.ogg", Kenney + "glass_001.ogg", Breaking + "glass_hit_02.ogg", Kenney + "glass_002.ogg");
            var bookHit = Set("Hit_Book", 0.8f, Breaking + "wood_hit_01.ogg", Breaking + "wood_hit_02.ogg", Breaking + "wood_hit_03.ogg");
            var potHit = Set("Hit_CactusPot", 0.85f, Breaking + "rock_hit_01.ogg", Breaking + "rock_falling_01.ogg", Breaking + "rock_falling_02.ogg");
            var mugBreak = Set("Break_Mug", 0.85f, Breaking + "glass_breaking_01.ogg", Breaking + "glass_breaking_02.ogg", Breaking + "glass_breaking_03.ogg");
            var potBreak = Set("Break_CactusPot", 0.9f, Breaking + "rock_breaking_01.ogg", Breaking + "rock_breaking_02.ogg", Breaking + "rock_breaking_03.ogg");
            var pop = Set("Break_Pop", 0.6f, Pops + "pop1.ogg", Pops + "pop2.ogg", Pops + "pop3.ogg");
            var cupHit = Set("Hit_PaperCup", 0.6f, Kenney + "drop_001.ogg", Kenney + "drop_002.ogg", Kenney + "drop_003.ogg");
            var cupBreak = Set("Break_PaperCup", 0.65f, Kenney + "scratch_001.ogg", Kenney + "scratch_002.ogg", Kenney + "scratch_003.ogg");
            var lampHit = Set("Hit_DeskLamp", 0.75f, Breaking + "metal_hit_01.ogg", Breaking + "metal_hit_02.ogg", Breaking + "metal_hit_03.ogg");
            var lampBreak = Set("Break_DeskLamp", 0.8f, Breaking + "metal_falling_01.ogg", Breaking + "metal_falling_02.ogg");
            var plateHit = Set("Hit_Plate", 0.7f, Breaking + "glass_falling_01.ogg", Breaking + "glass_falling_02.ogg", Breaking + "glass_falling_03.ogg");
            var plateBreak = Set("Break_Plate", 0.85f, Breaking + "breaking_01.ogg", Breaking + "breaking_02.ogg", Breaking + "breaking_03.ogg");
            var donutHit = Set("Hit_Donut", 0.55f, Kenney + "close_001.ogg", Kenney + "close_002.ogg", Kenney + "close_003.ogg");
            var donutBreak = Set("Break_Donut", 0.6f, Splats + "squish_01.mp3", Splats + "squish_02.mp3", Splats + "squishsplat_impact.mp3");
            var milkHit = Set("Hit_MilkBottle", 0.7f, Kenney + "glass_003.ogg", Kenney + "glass_004.ogg", Kenney + "glass_005.ogg", Kenney + "glass_006.ogg");
            var candleHit = Set("Hit_Candle", 0.7f, Breaking + "wood_falling_01.ogg", Breaking + "wood_falling_02.ogg");
            var candleBreak = Set("Break_Candle", 0.7f, Breaking + "misc_01.ogg", Breaking + "misc_02.ogg", Breaking + "misc_03.ogg");
            var hourglassHit = Set("Hit_Hourglass", 0.65f, Kenney + "tick_001.ogg", Kenney + "tick_002.ogg", Kenney + "tick_004.ogg");
            var hourglassBreak = Set("Break_Hourglass", 0.85f, Breaking + "misc_04.ogg", Breaking + "misc_05.ogg", Breaking + "misc_06.ogg", Breaking + "misc_07.ogg");
            var pencilHit = Set("Hit_PencilCup", 0.7f, Breaking + "hit_01.ogg", Breaking + "hit_02.ogg", Breaking + "hit_03.ogg", Breaking + "hit_04.ogg");
            var pencilBreak = Set("Break_PencilCup", 0.75f, Breaking + "wood_breaking_01.ogg", Breaking + "wood_breaking_02.ogg", Breaking + "wood_breaking_03.ogg", Breaking + "wood_breaking_04.ogg");
            var canHit = Set("Hit_SodaCan", 0.7f, Breaking + "metal_hit_04.ogg", Breaking + "metal_hit_05.ogg", Breaking + "metal_hit_06.ogg");
            var canBreak = Set("Break_SodaCan", 0.75f, Breaking + "metal_falling_03.ogg", Breaking + "metal_falling_04.ogg", Breaking + "metal_falling_05.ogg");
            var padHit = Set("Hit_GameController", 0.6f, Kenney + "switch_001.ogg", Kenney + "switch_002.ogg", Kenney + "switch_003.ogg", Kenney + "switch_004.ogg");
            var padBreak = Set("Break_GameController", 0.65f, Kenney + "glitch_001.ogg", Kenney + "glitch_002.ogg", Kenney + "glitch_003.ogg", Kenney + "glitch_004.ogg");
            var fizzHit = Set("Hit_FizzySoda", 0.65f, Kenney + "toggle_001.ogg", Kenney + "toggle_002.ogg", Kenney + "toggle_003.ogg");
            var fizzBurst = Set("Break_FizzySoda", 0.95f, Pops + "pop1.ogg", Kenney + "maximize_001.ogg", Pops + "pop2.ogg",
                Kenney + "maximize_002.ogg", Pops + "pop3.ogg", Kenney + "maximize_003.ogg");
            var milkBreak = Set("Break_MilkBottle", 0.85f, Breaking + "glass_breaking_04.ogg", Breaking + "glass_breaking_05.ogg", Breaking + "glass_breaking_06.ogg");

            var kitchen = KitchenSets();
            foreach (var pair in RoomSets()) kitchen.Add(pair.Key, pair.Value);
            foreach (var pair in MoreSets()) kitchen.Add(pair.Key, pair.Value);
            foreach (var pair in BonusSets()) kitchen.Add(pair.Key, pair.Value);
            var library = VfxBuilder.LoadOrCreateLibrary();
            var feels = library.feels;
            for (int i = 0; i < feels.Length; i++)
            {
                switch (feels[i].kind)
                {
                    case PropKind.Mug: feels[i].hit = mugHit; feels[i].breakSound = mugBreak; break;
                    case PropKind.Book: feels[i].hit = bookHit; feels[i].breakSound = pop; break;
                    case PropKind.CactusPot: feels[i].hit = potHit; feels[i].breakSound = potBreak; break;
                    case PropKind.PaperCup: feels[i].hit = cupHit; feels[i].breakSound = cupBreak; break;
                    case PropKind.DeskLamp: feels[i].hit = lampHit; feels[i].breakSound = lampBreak; break;
                    case PropKind.Plate: feels[i].hit = plateHit; feels[i].breakSound = plateBreak; break;
                    case PropKind.Donut: feels[i].hit = donutHit; feels[i].breakSound = donutBreak; break;
                    case PropKind.MilkBottle: feels[i].hit = milkHit; feels[i].breakSound = milkBreak; break;
                    case PropKind.Candle: feels[i].hit = candleHit; feels[i].breakSound = candleBreak; break;
                    case PropKind.Hourglass: feels[i].hit = hourglassHit; feels[i].breakSound = hourglassBreak; break;
                    case PropKind.PencilCup: feels[i].hit = pencilHit; feels[i].breakSound = pencilBreak; break;
                    case PropKind.SodaCan: feels[i].hit = canHit; feels[i].breakSound = canBreak; break;
                    case PropKind.GameController: feels[i].hit = padHit; feels[i].breakSound = padBreak; break;
                    case PropKind.FizzySoda: feels[i].hit = fizzHit; feels[i].breakSound = fizzBurst; break;
                    default:
                        if (kitchen.TryGetValue(feels[i].kind, out var sets)) (feels[i].hit, feels[i].breakSound) = sets;
                        else (feels[i].hit, feels[i].breakSound) = (keycapHit, pop);
                        break;
                }
            }
            library.feels = feels;
            EditorUtility.SetDirty(library);
            OverridePresets();
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Kitchen kinds (Kitchen spec §6): each its own hit and break set. Dishes clink and shatter; food thuds softly
        /// and splats (Task 3's squish clips); the drink can rattles and clatters.
        /// </summary>
        private static Dictionary<PropKind, (SoundSet hit, SoundSet breakSound)> KitchenSets() => new Dictionary<PropKind, (SoundSet, SoundSet)>
        {
            [PropKind.DinnerPlate] = (Set("Hit_DinnerPlate", 0.7f, Breaking + "glass_falling_04.ogg", Breaking + "hit_05.ogg", Breaking + "hit_06.ogg"),
                Set("Break_DinnerPlate", 0.85f, Breaking + "glass_breaking_01.ogg", Breaking + "breaking_02.ogg", Breaking + "rock_breaking_01.ogg")),
            [PropKind.Bowl] = (Set("Hit_Bowl", 0.7f, Breaking + "hit_07.ogg", Breaking + "hit_08.ogg", Kenney + "drop_004.ogg"),
                Set("Break_Bowl", 0.85f, Breaking + "glass_breaking_02.ogg", Breaking + "breaking_03.ogg", Breaking + "rock_breaking_02.ogg")),
            [PropKind.Teapot] = (Set("Hit_Teapot", 0.75f, Kenney + "bong_001.ogg", Breaking + "hit_09.ogg", Breaking + "glass_hit_01.ogg"),
                Set("Break_Teapot", 0.9f, Breaking + "breaking_01.ogg", Breaking + "rock_breaking_03.ogg", Breaking + "glass_breaking_03.ogg")),
            [PropKind.WineGlass] = (Set("Hit_WineGlass", 0.6f, Kenney + "glass_001.ogg", Kenney + "glass_003.ogg", Kenney + "glass_005.ogg"),
                Set("Break_WineGlass", 0.85f, Breaking + "glass_breaking_04.ogg", Breaking + "glass_breaking_05.ogg", Breaking + "glass_falling_03.ogg")),
            [PropKind.JamJar] = (Set("Hit_JamJar", 0.65f, Breaking + "hit_10.ogg", Breaking + "hit_11.ogg", Kenney + "close_004.ogg"),
                Set("Break_JamJar", 0.8f, Splats + "impactsplat01.wav", Splats + "impactsplat02.wav", Splats + "squish_03.mp3")),
            [PropKind.KetchupBottle] = (Set("Hit_KetchupBottle", 0.65f, Kenney + "open_001.ogg", Kenney + "open_002.ogg", Breaking + "hit_12.ogg"),
                Set("Break_KetchupBottle", 0.8f, Splats + "impactsplat03.wav", Splats + "impactsplat04.wav", Splats + "squish_04.mp3")),
            [PropKind.DrinkCan] = (Set("Hit_DrinkCan", 0.7f, Breaking + "falling_01.ogg", Breaking + "falling_02.ogg", Breaking + "metal_hit_06.ogg"),
                Set("Break_DrinkCan", 0.75f, Breaking + "metal_falling_01.ogg", Breaking + "metal_falling_03.ogg", Breaking + "metal_falling_05.ogg")),
            [PropKind.Apple] = (Set("Hit_Apple", 0.6f, Kenney + "back_001.ogg", Kenney + "back_002.ogg", Kenney + "back_003.ogg"),
                Set("Break_Apple", 0.75f, Splats + "squish_05.mp3", Splats + "squish_06.mp3", Splats + "impactsplat07.wav")),
            [PropKind.Tomato] = (Set("Hit_Tomato", 0.6f, Kenney + "back_004.ogg", Kenney + "scroll_001.ogg", Kenney + "scroll_002.ogg"),
                Set("Break_Tomato", 0.75f, Splats + "impactsplat05.wav", Splats + "impactsplat06.wav", Splats + "squishpop.mp3")),
            [PropKind.Cheese] = (Set("Hit_Cheese", 0.6f, Breaking + "falling_03.ogg", Breaking + "falling_04.ogg", Kenney + "scroll_003.ogg"),
                Set("Break_Cheese", 0.7f, Splats + "squish_01.mp3", Splats + "impactsplat08.wav", Splats + "squish_05.mp3")),
            [PropKind.Burger] = (Set("Hit_Burger", 0.6f, Breaking + "falling_05.ogg", Breaking + "falling_06.ogg", Kenney + "scroll_004.ogg"),
                Set("Break_Burger", 0.75f, Splats + "impactsplat02.wav", Splats + "impactsplat06.wav", Splats + "squish_06.mp3")),
            [PropKind.Cupcake] = (Set("Hit_Cupcake", 0.55f, Kenney + "select_002.ogg", Kenney + "select_003.ogg", Kenney + "select_004.ogg"),
                Set("Break_Cupcake", 0.7f, Splats + "squishpop.mp3", Splats + "squish_02.mp3", Splats + "impactsplat07.wav")),
            [PropKind.Croissant] = (Set("Hit_Croissant", 0.55f, Kenney + "scratch_004.ogg", Kenney + "scratch_005.ogg", Kenney + "scroll_005.ogg"),
                Set("Break_Croissant", 0.7f, Splats + "squish_03.mp3", Splats + "squish_04.mp3", Splats + "impactsplat08.wav")),
            [PropKind.Sandwich] = (Set("Hit_Sandwich", 0.6f, Breaking + "falling_07.ogg", Breaking + "hit_13.ogg", Kenney + "select_005.ogg"),
                Set("Break_Sandwich", 0.75f, Splats + "impactsplat04.wav", Splats + "impactsplat05.wav", Splats + "squish_01.mp3")),
        };

        /// <summary>
        /// Rooms 6–8 kinds (rooms 6–8 spec §4): each its own sets, mixed from the clips already in the game by material.
        /// Treats thud and squish; glass clinks and smashes; game pieces click and clack like wood; pumpkins thump.
        /// </summary>
        private static Dictionary<PropKind, (SoundSet hit, SoundSet breakSound)> RoomSets() => new Dictionary<PropKind, (SoundSet, SoundSet)>
        {
            [PropKind.Pie] = (Set("Hit_Pie", 0.6f, Breaking + "falling_01.ogg", Kenney + "back_002.ogg", Kenney + "drop_002.ogg"),
                Set("Break_Pie", 0.75f, Splats + "squishsplat_impact.mp3", Splats + "impactsplat03.wav", Splats + "squish_02.mp3")),
            [PropKind.Baguette] = (Set("Hit_Baguette", 0.55f, Breaking + "wood_hit_01.ogg", Kenney + "scratch_001.ogg", Kenney + "scroll_002.ogg"),
                Set("Break_Baguette", 0.7f, Splats + "squish_04.mp3", Breaking + "wood_breaking_01.ogg", Splats + "impactsplat01.wav")),
            [PropKind.WaffleStack] = (Set("Hit_WaffleStack", 0.55f, Kenney + "scroll_001.ogg", Kenney + "drop_003.ogg", Kenney + "back_003.ogg"),
                Set("Break_WaffleStack", 0.7f, Splats + "squish_05.mp3", Splats + "impactsplat04.wav", Splats + "squishpop.mp3")),
            [PropKind.WineBottle] = (Set("Hit_WineBottle", 0.65f, Kenney + "glass_002.ogg", Kenney + "glass_004.ogg", Breaking + "glass_hit_02.ogg"),
                Set("Break_WineBottle", 0.9f, Breaking + "glass_breaking_06.ogg", Breaking + "glass_breaking_01.ogg", Breaking + "glass_falling_02.ogg")),
            [PropKind.Thermos] = (Set("Hit_Thermos", 0.7f, Breaking + "metal_hit_01.ogg", Breaking + "metal_hit_03.ogg", Kenney + "bong_001.ogg"),
                Set("Break_Thermos", 0.75f, Breaking + "metal_falling_02.ogg", Breaking + "metal_falling_04.ogg", Pops + "pop2.ogg")),
            [PropKind.PicnicBasket] = (Set("Hit_PicnicBasket", 0.7f, Breaking + "wood_falling_01.ogg", Breaking + "wood_hit_02.ogg", Kenney + "drop_001.ogg"),
                Set("Break_PicnicBasket", 0.8f, Breaking + "wood_breaking_02.ogg", Breaking + "wood_breaking_03.ogg", Pops + "pop3.ogg")),
            [PropKind.Bread] = (Set("Hit_Bread", 0.6f, Breaking + "falling_02.ogg", Kenney + "drop_004.ogg", Kenney + "back_004.ogg"),
                Set("Break_Bread", 0.7f, Splats + "squish_06.mp3", Splats + "impactsplat05.wav", Pops + "pop1.ogg")),
            [PropKind.Muffin] = (Set("Hit_Muffin", 0.55f, Kenney + "select_001.ogg", Kenney + "select_003.ogg", Kenney + "close_002.ogg"),
                Set("Break_Muffin", 0.7f, Splats + "squishpop.mp3", Splats + "squish_03.mp3", Splats + "impactsplat06.wav")),
            [PropKind.Die] = (Set("Hit_Die", 0.6f, Kenney + "click_002.ogg", Kenney + "tick_001.ogg", Kenney + "click_004.ogg"),
                Set("Break_Die", 0.65f, Pops + "pop1.ogg", Kenney + "pluck_001.ogg", Pops + "pop3.ogg")),
            [PropKind.Meeple] = (Set("Hit_Meeple", 0.6f, Breaking + "wood_hit_03.ogg", Kenney + "tick_002.ogg", Kenney + "click_001.ogg"),
                Set("Break_Meeple", 0.65f, Kenney + "pluck_002.ogg", Pops + "pop2.ogg", Kenney + "minimize_001.ogg")),
            [PropKind.Pawn] = (Set("Hit_Pawn", 0.6f, Breaking + "hit_02.ogg", Kenney + "tick_004.ogg", Kenney + "click_003.ogg"),
                Set("Break_Pawn", 0.65f, Kenney + "minimize_002.ogg", Pops + "pop3.ogg", Breaking + "wood_breaking_04.ogg")),
            [PropKind.Domino] = (Set("Hit_Domino", 0.6f, Kenney + "switch_001.ogg", Kenney + "switch_003.ogg", Breaking + "hit_04.ogg"),
                Set("Break_Domino", 0.65f, Kenney + "minimize_003.ogg", Pops + "pop1.ogg", Kenney + "toggle_002.ogg")),
            [PropKind.BoardHouse] = (Set("Hit_BoardHouse", 0.6f, Breaking + "wood_falling_02.ogg", Kenney + "close_003.ogg", Breaking + "hit_06.ogg"),
                Set("Break_BoardHouse", 0.65f, Breaking + "wood_breaking_01.ogg", Pops + "pop2.ogg", Kenney + "question_001.ogg")),
            [PropKind.Pumpkin] = (Set("Hit_Pumpkin", 0.65f, Kenney + "back_001.ogg", Breaking + "falling_06.ogg", Kenney + "drop_002.ogg"),
                Set("Break_Pumpkin", 0.8f, Splats + "impactsplat07.wav", Splats + "squish_01.mp3", Splats + "impactsplat02.wav")),
            [PropKind.JackOLantern] = (Set("Hit_JackOLantern", 0.75f, Breaking + "rock_hit_01.ogg", Breaking + "falling_07.ogg", Kenney + "bong_001.ogg"),
                Set("Break_JackOLantern", 0.9f, Splats + "impactsplat08.wav", Breaking + "rock_breaking_03.ogg", Splats + "squishsplat_impact.mp3")),
            [PropKind.Skull] = (Set("Hit_Skull", 0.65f, Breaking + "hit_08.ogg", Breaking + "rock_falling_01.ogg", Kenney + "glitch_001.ogg"),
                Set("Break_Skull", 0.8f, Breaking + "rock_breaking_01.ogg", Breaking + "breaking_03.ogg", Kenney + "glitch_003.ogg")),
            [PropKind.SkullCandle] = (Set("Hit_SkullCandle", 0.65f, Breaking + "hit_10.ogg", Breaking + "wood_falling_01.ogg", Kenney + "glitch_002.ogg"),
                Set("Break_SkullCandle", 0.75f, Breaking + "misc_02.ogg", Breaking + "rock_breaking_02.ogg", Kenney + "glitch_004.ogg")),
            [PropKind.CandleTrio] = (Set("Hit_CandleTrio", 0.65f, Breaking + "hit_12.ogg", Breaking + "wood_falling_02.ogg", Kenney + "open_001.ogg"),
                Set("Break_CandleTrio", 0.75f, Breaking + "misc_05.ogg", Breaking + "misc_06.ogg", Pops + "pop1.ogg")),
            [PropKind.Lantern] = (Set("Hit_Lantern", 0.7f, Breaking + "metal_hit_02.ogg", Kenney + "glass_006.ogg", Breaking + "glass_hit_01.ogg"),
                Set("Break_Lantern", 0.9f, Breaking + "glass_breaking_03.ogg", Breaking + "glass_breaking_05.ogg", Breaking + "metal_falling_03.ogg")),
        };

        /// <summary>
        /// Rooms 9–12 kinds (rooms 9–12 spec §4): each its own sets, mixed from the clips already in the game by material.
        /// Ceramics clink, pots and tins clang, food squishes, wood and toys clack, cloth thuds softly.
        /// </summary>
        private static Dictionary<PropKind, (SoundSet hit, SoundSet breakSound)> MoreSets() => new Dictionary<PropKind, (SoundSet, SoundSet)>
        {
            [PropKind.Mustard] = (Set("Hit_Mustard", 0.6f, Breaking + "hit_03.ogg", Kenney + "drop_001.ogg", Kenney + "tick_001.ogg"),
                Set("Break_Mustard", 0.7f, Splats + "squish_05.mp3", Pops + "pop2.ogg", Splats + "impactsplat01.wav")),
            [PropKind.SpiceJar] = (Set("Hit_SpiceJar", 0.6f, Kenney + "glass_001.ogg", Breaking + "hit_05.ogg", Kenney + "glass_003.ogg"),
                Set("Break_SpiceJar", 0.7f, Breaking + "misc_01.ogg", Pops + "pop1.ogg", Breaking + "breaking_01.ogg")),
            [PropKind.SoupBowl] = (Set("Hit_SoupBowl", 0.6f, Kenney + "glass_005.ogg", Breaking + "hit_07.ogg", Kenney + "bong_001.ogg"),
                Set("Break_SoupBowl", 0.75f, Splats + "impactsplat03.wav", Breaking + "breaking_02.ogg", Splats + "squish_06.mp3")),
            [PropKind.StockPot] = (Set("Hit_StockPot", 0.75f, Breaking + "metal_hit_01.ogg", Breaking + "metal_hit_04.ogg", Kenney + "bong_001.ogg"),
                Set("Break_StockPot", 0.8f, Breaking + "metal_falling_01.ogg", Breaking + "metal_falling_05.ogg", Pops + "pop3.ogg")),
            [PropKind.MenuCard] = (Set("Hit_MenuCard", 0.5f, Kenney + "scratch_002.ogg", Kenney + "scroll_003.ogg", Kenney + "switch_002.ogg"),
                Set("Break_MenuCard", 0.6f, Kenney + "scroll_004.ogg", Pops + "pop2.ogg", Kenney + "close_001.ogg")),
            [PropKind.DinerMeal] = (Set("Hit_DinerMeal", 0.65f, Breaking + "falling_03.ogg", Kenney + "drop_003.ogg", Breaking + "hit_09.ogg"),
                Set("Break_DinerMeal", 0.8f, Splats + "impactsplat05.wav", Splats + "squishsplat_impact.mp3", Splats + "squish_02.mp3")),
            [PropKind.Macaron] = (Set("Hit_Macaron", 0.5f, Kenney + "select_002.ogg", Kenney + "tick_002.ogg", Kenney + "select_004.ogg"),
                Set("Break_Macaron", 0.6f, Splats + "squishpop.mp3", Pops + "pop1.ogg", Kenney + "pluck_001.ogg")),
            [PropKind.CreamPuff] = (Set("Hit_CreamPuff", 0.5f, Kenney + "select_005.ogg", Kenney + "close_004.ogg", Kenney + "select_001.ogg"),
                Set("Break_CreamPuff", 0.65f, Splats + "squish_01.mp3", Splats + "squishpop.mp3", Pops + "pop3.ogg")),
            [PropKind.Egg] = (Set("Hit_Egg", 0.55f, Kenney + "tick_004.ogg", Breaking + "hit_11.ogg", Kenney + "click_001.ogg"),
                Set("Break_Egg", 0.75f, Breaking + "breaking_03.ogg", Splats + "impactsplat06.wav", Splats + "squish_03.mp3")),
            [PropKind.CookieTin] = (Set("Hit_CookieTin", 0.7f, Breaking + "metal_hit_02.ogg", Breaking + "metal_hit_03.ogg", Kenney + "toggle_001.ogg"),
                Set("Break_CookieTin", 0.75f, Breaking + "metal_falling_02.ogg", Breaking + "metal_falling_03.ogg", Kenney + "open_002.ogg")),
            [PropKind.FlourSack] = (Set("Hit_FlourSack", 0.7f, Breaking + "falling_04.ogg", Kenney + "drop_004.ogg", Breaking + "falling_05.ogg"),
                Set("Break_FlourSack", 0.8f, Breaking + "misc_03.ogg", Splats + "impactsplat08.wav", Pops + "pop2.ogg")),
            [PropKind.MixingBowl] = (Set("Hit_MixingBowl", 0.65f, Kenney + "glass_002.ogg", Breaking + "hit_13.ogg", Breaking + "glass_hit_01.ogg"),
                Set("Break_MixingBowl", 0.75f, Breaking + "misc_04.ogg", Breaking + "rock_breaking_01.ogg", Pops + "pop1.ogg")),
            [PropKind.CinnamonRoll] = (Set("Hit_CinnamonRoll", 0.55f, Kenney + "back_002.ogg", Kenney + "scroll_001.ogg", Kenney + "drop_002.ogg"),
                Set("Break_CinnamonRoll", 0.7f, Splats + "squish_04.mp3", Splats + "impactsplat02.wav", Pops + "pop3.ogg")),
            [PropKind.ToyBlock] = (Set("Hit_ToyBlock", 0.6f, Breaking + "wood_hit_01.ogg", Breaking + "wood_hit_02.ogg", Kenney + "click_002.ogg"),
                Set("Break_ToyBlock", 0.7f, Breaking + "wood_breaking_03.ogg", Pops + "pop1.ogg", Kenney + "maximize_001.ogg")),
            [PropKind.GemDie] = (Set("Hit_GemDie", 0.6f, Kenney + "glass_004.ogg", Kenney + "click_003.ogg", Kenney + "tick_001.ogg"),
                Set("Break_GemDie", 0.65f, Kenney + "maximize_002.ogg", Pops + "pop2.ogg", Kenney + "glass_006.ogg")),
            [PropKind.Pillow] = (Set("Hit_Pillow", 0.5f, Kenney + "back_003.ogg", Kenney + "back_004.ogg", Kenney + "drop_001.ogg"),
                Set("Break_Pillow", 0.6f, Kenney + "minimize_001.ogg", Pops + "pop3.ogg", Kenney + "maximize_003.ogg")),
            [PropKind.Parcel] = (Set("Hit_Parcel", 0.6f, Breaking + "wood_falling_01.ogg", Kenney + "close_002.ogg", Kenney + "scratch_003.ogg"),
                Set("Break_Parcel", 0.7f, Breaking + "wood_breaking_02.ogg", Kenney + "open_001.ogg", Pops + "pop1.ogg")),
            [PropKind.Crate] = (Set("Hit_Crate", 0.75f, Breaking + "wood_hit_03.ogg", Breaking + "wood_falling_02.ogg", Breaking + "hit_01.ogg"),
                Set("Break_Crate", 0.85f, Breaking + "wood_breaking_01.ogg", Breaking + "wood_breaking_04.ogg", Pops + "pop2.ogg")),
            [PropKind.Carrot] = (Set("Hit_Carrot", 0.55f, Kenney + "switch_004.ogg", Breaking + "hit_06.ogg", Kenney + "tick_004.ogg"),
                Set("Break_Carrot", 0.7f, Breaking + "misc_07.ogg", Splats + "squish_05.mp3", Pops + "pop3.ogg")),
            [PropKind.Onion] = (Set("Hit_Onion", 0.55f, Kenney + "back_001.ogg", Breaking + "falling_01.ogg", Kenney + "drop_003.ogg"),
                Set("Break_Onion", 0.7f, Splats + "impactsplat04.wav", Splats + "squish_06.mp3", Pops + "pop1.ogg")),
            [PropKind.Potato] = (Set("Hit_Potato", 0.6f, Breaking + "rock_hit_01.ogg", Breaking + "falling_02.ogg", Kenney + "drop_004.ogg"),
                Set("Break_Potato", 0.7f, Breaking + "rock_falling_02.ogg", Splats + "squish_01.mp3", Pops + "pop2.ogg")),
            [PropKind.Lettuce] = (Set("Hit_Lettuce", 0.55f, Kenney + "scratch_001.ogg", Kenney + "scroll_005.ogg", Kenney + "scratch_005.ogg"),
                Set("Break_Lettuce", 0.7f, Splats + "squish_02.mp3", Splats + "impactsplat07.wav", Kenney + "minimize_002.ogg")),
            [PropKind.Grapes] = (Set("Hit_Grapes", 0.55f, Kenney + "select_003.ogg", Kenney + "pluck_002.ogg", Kenney + "tick_002.ogg"),
                Set("Break_Grapes", 0.7f, Splats + "squishsplat_impact.mp3", Splats + "impactsplat01.wav", Pops + "pop3.ogg")),
            [PropKind.Cooler] = (Set("Hit_Cooler", 0.75f, Breaking + "hit_10.ogg", Breaking + "metal_hit_05.ogg", Kenney + "bong_001.ogg"),
                Set("Break_Cooler", 0.85f, Breaking + "breaking_01.ogg", Breaking + "metal_falling_04.ogg", Kenney + "open_002.ogg")),
        };

        /// <summary>Bonus set Birthday Bash kinds: paper rustles and pops, cakes squish, the cup clacks, the piñata thuds and
        /// bursts. Mixed from clips already in the game.</summary>
        private static Dictionary<PropKind, (SoundSet hit, SoundSet breakSound)> BonusSets() => new Dictionary<PropKind, (SoundSet, SoundSet)>
        {
            [PropKind.GiftBoxSmall] = (Set("Hit_GiftBox", 0.55f, Kenney + "close_002.ogg", Kenney + "scratch_003.ogg", Kenney + "drop_001.ogg"),
                Set("Break_GiftBox", 0.65f, Kenney + "open_001.ogg", Pops + "pop1.ogg", Kenney + "scroll_004.ogg")),
            [PropKind.GiftBoxTall] = (Set("Hit_GiftBoxTall", 0.55f, Kenney + "close_001.ogg", Kenney + "scratch_002.ogg", Kenney + "drop_003.ogg"),
                Set("Break_GiftBoxTall", 0.65f, Kenney + "open_002.ogg", Pops + "pop2.ogg", Kenney + "scroll_003.ogg")),
            [PropKind.CakeBig] = (Set("Hit_CakeBig", 0.55f, Kenney + "back_002.ogg", Kenney + "drop_002.ogg", Kenney + "select_005.ogg"),
                Set("Break_CakeBig", 0.75f, Splats + "impactsplat02.wav", Splats + "squish_01.mp3", Splats + "squishsplat_impact.mp3")),
            [PropKind.CakeSmall] = (Set("Hit_CakeSmall", 0.5f, Kenney + "back_001.ogg", Kenney + "select_004.ogg", Kenney + "drop_004.ogg"),
                Set("Break_CakeSmall", 0.7f, Splats + "squish_03.mp3", Splats + "squishpop.mp3", Splats + "impactsplat05.wav")),
            [PropKind.PartyCup] = (Set("Hit_PartyCup", 0.5f, Kenney + "click_004.ogg", Kenney + "tick_004.ogg", Kenney + "switch_002.ogg"),
                Set("Break_PartyCup", 0.6f, Pops + "pop3.ogg", Kenney + "minimize_001.ogg", Kenney + "pluck_001.ogg")),
            [PropKind.PartyHat] = (Set("Hit_PartyHat", 0.5f, Kenney + "scratch_002.ogg", Kenney + "tick_002.ogg", Kenney + "switch_002.ogg"),
                Set("Break_PartyHat", 0.6f, Pops + "pop2.ogg", Kenney + "maximize_001.ogg", Kenney + "scroll_001.ogg")),
            [PropKind.Pinata] = (Set("Hit_Pinata", 0.65f, Breaking + "falling_04.ogg", Kenney + "back_003.ogg", Kenney + "drop_004.ogg"),
                Set("Break_Pinata", 0.8f, Breaking + "misc_03.ogg", Pops + "pop1.ogg", Kenney + "maximize_002.ogg")),
        };

        private static SoundSet Set(string name, float volume, params string[] clipPaths)
        {
            string path = $"{SetsFolder}/{name}.asset";
            var set = AssetDatabase.LoadAssetAtPath<SoundSet>(path);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<SoundSet>();
                set.volume = volume;
                AssetDatabase.CreateAsset(set, path);
            }
            set.clips = new AudioClip[clipPaths.Length];
            for (int i = 0; i < clipPaths.Length; i++)
                set.clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPaths[i])
                               ?? throw new FileNotFoundException($"Sound missing: {clipPaths[i]} (run tools/assets/import-packs.sh)");
            EditorUtility.SetDirty(set);
            return set;
        }

        private static void OverridePresets()
        {
            var presets = AssetDatabase.LoadAssetAtPath<SfxPresets>(PrototypeAssetBuilder.ConfigFolder + "/SfxPresets.asset");
            if (presets == null) return;
            foreach (var preset in presets.Presets)
            {
                preset.clipOverride = preset.id switch
                {
                    SfxId.Twang => Clip(Kenney + "pluck_001.ogg"),
                    SfxId.Win => Clip(Kenney + "confirmation_002.ogg"),
                    SfxId.Lose => Clip(Kenney + "question_001.ogg"),
                    SfxId.Ui => Clip(Kenney + "select_001.ogg"),
                    _ => preset.clipOverride,
                };
            }
            EditorUtility.SetDirty(presets);
        }

        private static AudioClip Clip(string path) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>(path) ?? throw new FileNotFoundException($"Sound missing: {path}");
    }
}
