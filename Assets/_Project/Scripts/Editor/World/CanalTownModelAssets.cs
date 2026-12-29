using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Editor.Rendering;
using Stilargo.Editor.World.Remains;
using Stilargo.Gameplay.City;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// The Blender-built canal-town models (buildings, quays, bridge, pond pieces, boat, fountain, well, square, market, green-space, countryside and street pieces; <c>Tools/Art/build_*.py</c> on the
    /// shared <c>canal_kit.py</c>, see <c>docs/CanalTownArtList.md</c>) as prefabs. All of them use the kit's material slot
    /// names, remapped here to HDRP materials; keep this map in step with <c>MATERIALS</c> in <c>canal_kit.py</c>.
    /// </summary>
    public static class CanalTownModelAssets
    {
        // Poly Haven CC0 scans; tile sizes are the real-world sizes Poly Haven lists for them.
        private const string BrickTextures = "red_brick";
        private const string PaintedWoodTextures = "distressed_painted_planks";
        private const string DoorWoodTextures = "weathered_planks";
        private const string TimberTextures = "weathered_brown_planks";
        private const float WoodMetresPerTile = 2f;
        private const string IronTextures = "rusty_painted_metal";
        private const float IronMetresPerTile = 1f;
        private const string BoardTextures = "green_rough_planks";
        private const float DoorLeafMetresPerTile = 2.5f;
        private const float BoardMetresPerTile = 1.1f;
        private const float BrickMetresPerTile = 1.4f;
        private const string StoneTextures = "beige_wall_001";
        private const float StoneMetresPerTile = 2f;

        // Quays, bridges and dressed stone: old, pitted and mossy (Poly Haven, CC0). The stone scan is orange, so its
        // tints pull it to grey.
        private const string MossyStoneTextures = "rock_pitted_mossy";
        private const string MossyBrickTextures = "brick_moss_001";
        private const string RuinStoneTextures = "worn_rock_natural_01";
        private const float RubbleMetresPerTile = 1.2f;
        private const string CobbleTextures = "cobblestone_pavement";
        private const float CobbleMetresPerTile = 2f;
        private const string BrokenPlasterTextures = "rough_plaster_broken";
        private const string DamagedPlasterTextures = "damaged_plaster";
        private const string SmoothPlasterTextures = "yellow_plaster";
        private const float PlasterMetresPerTile = 3f;
        private const string PlaneBarkTextures = "bark_platanus";
        private const string PineBarkTextures = "pine_bark";
        private const float BarkMetresPerTile = 1.2f;
        private const string StreetGroundScript = "Tools/Art/build_street_ground.py";
        private const string CoverPieceScript = "Tools/Art/build_cover_pieces.py";
        private const string TreeScript = "Tools/Art/build_trees.py";
        private const string LeafCardTextures = "leaf_cards";
        private const string PlaneLeafCardTextures = "plane_leaf_cards";
        private const string MossTextures = "moss_wood";
        private const float MossMetresPerTile = 0.8f;
        private const string AshLeafCardTextures = "ash_leaf_cards";
        private const string BirchLeafCardTextures = "birch_leaf_cards";
        private const string WheatCardTextures = "wheat_cards";
        private const string GrassTextures = "Grass004";
        private const float GrassMetresPerTile = 2.5f;
        private const string SoilTextures = "farm_soil";
        private const float SoilMetresPerTile = 2f;

        private const string RowHouseScript = "Tools/Art/build_row_houses.py";
        private const string StreetBuildingScript = "Tools/Art/build_street_buildings.py";

        /// <summary>
        /// Models rebuilt on the Blender building kit (<c>Tools/Art/kit</c>, docs/asset-rollout-plan.md): baked into
        /// sheets of their own, so they use <see cref="BakedBuildingLooks"/> and keep their materials beside the prefab.
        /// </summary>
        internal static readonly HashSet<string> KitBakedModels = new HashSet<string>
        {
            "RowHouse", "RowHouseNarrowA", "RowHouseNarrowB", "RowHouseMidA", "RowHouseMidB", "RowHouseMidShop",
            "RowHouseWideA", "RowHouseWideB", "RowHouseWideShop", "CornerHouse", "Townhouse", "Tavern", "DetachedHome",
        };

        // Stone and iron that has stood untended for a century (built with --ruins).
        private static readonly HashSet<string> WornProps = new HashSet<string>
        {
            "GardenWall", "Fountain", "Well", "Monument", "StoneBench", "Milestone", "WaysideShrine", "TownSign", "Gazebo",
        };

        /// <summary>Row-house variants and the plot they fit; keep in step with VARIANTS in build_row_houses.py.</summary>
        private static readonly (string Name, float FrontageMetres, int Storeys)[] RowHouseVariants =
        {
            ("RowHouseNarrowA", 6f, 3),
            ("RowHouseNarrowB", 6f, 4),
            ("RowHouseMidA", 8f, 3),
            ("RowHouseMidB", 8f, 4),
            ("RowHouseMidShop", 8f, 3),
            ("RowHouseWideA", 10f, 3),
            ("RowHouseWideB", 10f, 4),
            ("RowHouseWideShop", 10f, 4),
        };

        // Every model shares the kit's slot names, so one set of materials serves them all.
        internal const string MaterialFolder = "CanalTownMaterials";

        /// <summary>Model name and the Blender script that builds it.</summary>
        private static readonly (string Name, string Script)[] Models =
        {
            ("RowHouse", RowHouseScript),
            ("RowHouseNarrowA", RowHouseScript),
            ("RowHouseNarrowB", RowHouseScript),
            ("RowHouseMidA", RowHouseScript),
            ("RowHouseMidB", RowHouseScript),
            ("RowHouseMidShop", RowHouseScript),
            ("RowHouseWideA", RowHouseScript),
            ("RowHouseWideB", RowHouseScript),
            ("RowHouseWideShop", RowHouseScript),
            ("CornerHouse", StreetBuildingScript),
            ("Townhouse", StreetBuildingScript),
            ("DetachedHome", StreetBuildingScript),
            ("Farmhouse", "Tools/Art/build_farmhouse.py"),
            ("Workshop", "Tools/Art/build_workshop.py"),
            ("Church", "Tools/Art/build_church.py"),
            ("School", "Tools/Art/build_school.py"),
            ("Tavern", StreetBuildingScript),
            ("QuayWall", "Tools/Art/build_quay.py"),
            ("QuaySteps", "Tools/Art/build_quay.py"),
            ("Bridge", "Tools/Art/build_bridge.py"),
            ("PondEdge", "Tools/Art/build_pond.py"),
            ("PondCorner", "Tools/Art/build_pond.py"),
            ("Reeds", "Tools/Art/build_pond.py"),
            ("LilyPads", "Tools/Art/build_pond.py"),
            ("RowingBoat", "Tools/Art/build_rowing_boat.py"),
            ("CoverKerbStone", CoverPieceScript),
            ("CoverWallStub", CoverPieceScript),
            ("CoverRubbleHeap", CoverPieceScript),
            ("CoverSunkenBlock", CoverPieceScript),
            ("CoverSoilBank", CoverPieceScript),
            ("CoverToppledPost", CoverPieceScript),
            ("KerbWorn", StreetGroundScript),
            ("KerbSunken", StreetGroundScript),
            ("KerbBroken", StreetGroundScript),
            ("KerbBuried", StreetGroundScript),
            ("Fountain", "Tools/Art/build_fountain.py"),
            ("Well", "Tools/Art/build_fountain.py"),
            ("SquareInlay", "Tools/Art/build_square_props.py"),
            ("ChurchForecourt", "Tools/Art/build_square_props.py"),
            ("StoneBench", "Tools/Art/build_square_props.py"),
            ("Planter", "Tools/Art/build_square_props.py"),
            ("CafeTerrace", "Tools/Art/build_square_props.py"),
            ("MarketStall", "Tools/Art/build_market.py"),
            ("MarketHall", "Tools/Art/build_market.py"),
            ("PlaneTree", TreeScript),
            ("UmbrellaPine", TreeScript),
            ("Willow", TreeScript),
            ("FruitTreeA", TreeScript),
            ("FruitTreeB", TreeScript),
            ("FruitTreeC", TreeScript),
            ("Shrub", TreeScript),
            ("AshTreeA", TreeScript),
            ("AshTreeB", TreeScript),
            ("BirchTreeA", TreeScript),
            ("BirchTreeB", TreeScript),
            ("PlaneFallen", TreeScript),
            ("Gazebo", "Tools/Art/build_garden_props.py"),
            ("Monument", "Tools/Art/build_garden_props.py"),
            ("HedgeSegment", "Tools/Art/build_garden_props.py"),
            ("GardenWall", "Tools/Art/build_garden_props.py"),
            ("VegetableBed", "Tools/Art/build_garden_props.py"),
            ("WashingLine", "Tools/Art/build_garden_props.py"),
            ("FarmCart", "Tools/Art/build_garden_props.py"),
            ("HayStack", "Tools/Art/build_garden_props.py"),
            ("WoodPile", "Tools/Art/build_garden_props.py"),
            ("WheatPatch", "Tools/Art/build_countryside.py"),
            ("VegetableRows", "Tools/Art/build_countryside.py"),
            ("WildflowerClump", "Tools/Art/build_countryside.py"),
            ("RockA", "Tools/Art/build_countryside.py"),
            ("RockB", "Tools/Art/build_countryside.py"),
            ("Sheep", "Tools/Art/build_countryside.py"),
            ("FenceSegment", "Tools/Art/build_countryside.py"),
            ("Milestone", "Tools/Art/build_countryside.py"),
            ("WaysideShrine", "Tools/Art/build_countryside.py"),
            ("TownSign", "Tools/Art/build_countryside.py"),
            ("StreetLamp", "Tools/Art/build_street_props.py"),
            ("ParkBench", "Tools/Art/build_street_props.py"),
            ("CrateStack", "Tools/Art/build_street_props.py"),
            ("BarrelGroup", "Tools/Art/build_street_props.py"),
            ("StreetPlanter", "Tools/Art/build_street_props.py"),
            ("Handcart", "Tools/Art/build_street_props.py"),
        };

        internal static readonly Dictionary<string, HouseMaterialLook> Looks = new Dictionary<string, HouseMaterialLook>
        {
            { "PlasterOchre", HouseMaterialLook.Scanned(new Color(0.95f, 0.88f, 0.76f), BrokenPlasterTextures, PlasterMetresPerTile).Worn() },
            { "PlasterCream", HouseMaterialLook.Scanned(new Color(0.92f, 0.86f, 0.74f), DamagedPlasterTextures, PlasterMetresPerTile).Worn() },
            { "PlasterRose", HouseMaterialLook.Scanned(new Color(0.9f, 0.7f, 0.62f), DamagedPlasterTextures, PlasterMetresPerTile).Worn() },
            { "PlasterTerracotta", HouseMaterialLook.Scanned(new Color(0.85f, 0.56f, 0.4f), DamagedPlasterTextures, PlasterMetresPerTile).Worn() },
            { "PlasterSand", HouseMaterialLook.Scanned(new Color(0.95f, 0.9f, 0.8f), SmoothPlasterTextures, PlasterMetresPerTile).Worn() },
            { "Ashlar", HouseMaterialLook.Scanned(new Color(1f, 1f, 0.97f), MossyBrickTextures, 2.7f).Wearing(SurfaceWear.Quay) },
            { "Rubble", HouseMaterialLook.Scanned(new Color(0.7f, 0.64f, 0.55f), StoneTextures, RubbleMetresPerTile) },
            { "Brick", HouseMaterialLook.Scanned(new Color(0.9f, 0.88f, 0.86f), BrickTextures, BrickMetresPerTile) },
            { "Mortar", HouseMaterialLook.Plastered(new Color(0.6f, 0.55f, 0.47f), 0.1f) },
            { "Stone", HouseMaterialLook.Scanned(new Color(0.68f, 0.74f, 0.82f), MossyStoneTextures, 2.1f).Wearing(SurfaceWear.Quay) },
            { "StoneDark", HouseMaterialLook.Scanned(new Color(0.54f, 0.59f, 0.65f), MossyStoneTextures, 2.6f).Wearing(SurfaceWear.Quay) },
            // The ruin pieces in the streets; the scan is yellowish, so the tint pulls it to the cobbles' grey-brown.
            { "RuinStone", HouseMaterialLook.Scanned(new Color(0.5f, 0.55f, 0.62f), RuinStoneTextures, StoneMetresPerTile) },
            { "StoneGrime", HouseMaterialLook.Scanned(new Color(0.46f, 0.5f, 0.53f), MossyStoneTextures, 1.9f).Wearing(SurfaceWear.Quay) },
            // A painted dark green turned black by moonlight; the scan reflects as much as real moss.
            { "Moss", HouseMaterialLook.Scanned(new Color(0.92f, 0.95f, 0.75f), MossTextures, MossMetresPerTile) },
            { "RoofTileA", HouseMaterialLook.Weathered(new Color(0.6f, 0.27f, 0.14f), 0.25f) },
            { "RoofTileB", HouseMaterialLook.Weathered(new Color(0.64f, 0.3f, 0.16f), 0.25f) },
            { "RoofTileC", HouseMaterialLook.Weathered(new Color(0.56f, 0.25f, 0.13f), 0.25f) },
            { "TileDark", HouseMaterialLook.Weathered(new Color(0.48f, 0.21f, 0.11f), 0.2f) },
            { "TileLichen", HouseMaterialLook.Weathered(new Color(0.54f, 0.36f, 0.24f), 0.15f) },
            { "RoofUnder", HouseMaterialLook.Painted(new Color(0.12f, 0.08f, 0.06f), 0.1f) },
            { "Zinc", HouseMaterialLook.Weathered(new Color(0.55f, 0.57f, 0.58f), 0.55f) },
            { "Glass", HouseMaterialLook.Painted(new Color(0.04f, 0.05f, 0.06f), 0.92f).Wearing(SurfaceWear.Window) },
            { "Frame", HouseMaterialLook.Scanned(new Color(1f, 0.98f, 0.94f), PaintedWoodTextures, WoodMetresPerTile) },
            { "Shutter", HouseMaterialLook.Scanned(new Color(0.54f, 0.62f, 0.34f), PaintedWoodTextures, WoodMetresPerTile) },
            { "ShutterFaded", HouseMaterialLook.Scanned(new Color(0.76f, 0.83f, 0.59f), PaintedWoodTextures, WoodMetresPerTile) },
            { "ShutterBlue", HouseMaterialLook.Scanned(new Color(0.4f, 0.62f, 0.88f), PaintedWoodTextures, WoodMetresPerTile) },
            { "Curtain", HouseMaterialLook.Painted(new Color(0.75f, 0.72f, 0.64f), 0.1f) },
            { "Wood", HouseMaterialLook.Scanned(new Color(0.52f, 0.35f, 0.22f), DoorWoodTextures, WoodMetresPerTile) },
            { "Timber", HouseMaterialLook.Scanned(new Color(0.84f, 0.75f, 0.58f), TimberTextures, WoodMetresPerTile) },
            { "Iron", HouseMaterialLook.Scanned(new Color(0.2f, 0.2f, 0.2f), IronTextures, IronMetresPerTile) },
            // The start house's doors (Tools/Art/kit/doors.py): lighter tints than Wood and Iron keep the scans above ~0.03 albedo.
            // Fixed to the model, because a door swings; the world-mapped frame uses Timber.
            { "DoorPaint", HouseMaterialLook.ScannedOnModel(new Color(0.62f, 0.68f, 0.6f), PaintedWoodTextures, WoodMetresPerTile) },
            { "DoorLeaf", HouseMaterialLook.ScannedOnModel(new Color(0.95f, 0.95f, 0.94f), DoorWoodTextures, DoorLeafMetresPerTile) },
            { "DoorRaw", HouseMaterialLook.ScannedOnModel(new Color(1f, 0.9f, 0.74f), PaintedWoodTextures, WoodMetresPerTile) },
            { "DoorBoard", HouseMaterialLook.ScannedOnModel(new Color(0.7f, 0.78f, 0.68f), BoardTextures, BoardMetresPerTile) },
            { "DoorIron", HouseMaterialLook.ScannedOnModel(new Color(0.75f, 0.7f, 0.68f), IronTextures, IronMetresPerTile) },
            { "Bronze", HouseMaterialLook.Weathered(new Color(0.36f, 0.26f, 0.12f), 0.5f) },
            { "Terracotta", HouseMaterialLook.Weathered(new Color(0.55f, 0.32f, 0.18f), 0.2f) },
            { "CanvasA", HouseMaterialLook.Painted(new Color(0.7f, 0.66f, 0.56f), 0.1f) },
            { "CanvasB", HouseMaterialLook.Painted(new Color(0.5f, 0.16f, 0.12f), 0.1f) },
            { "Shade", HouseMaterialLook.Painted(new Color(0.06f, 0.05f, 0.04f), 0.05f) },
            { "FlowerRed", HouseMaterialLook.Painted(new Color(0.7f, 0.04f, 0.04f), 0.3f) },
            { "FlowerPink", HouseMaterialLook.Painted(new Color(0.8f, 0.35f, 0.45f), 0.3f) },
            { "FlowerWhite", HouseMaterialLook.Painted(new Color(0.8f, 0.8f, 0.76f), 0.3f) },
            { "Leaf", HouseMaterialLook.Painted(new Color(0.12f, 0.25f, 0.07f), 0.3f) },
            { "Plaque", HouseMaterialLook.Painted(new Color(0.8f, 0.79f, 0.75f), 0.4f) },
            { "LampGlow", HouseMaterialLook.Painted(new Color(0.9f, 0.7f, 0.4f), 0.8f).Wearing(SurfaceWear.Lamp) },
            { "Straw", HouseMaterialLook.Weathered(new Color(0.62f, 0.52f, 0.3f), 0.1f) },
            { "Cobble", HouseMaterialLook.Scanned(new Color(0.85f, 0.82f, 0.76f), CobbleTextures, CobbleMetresPerTile).Wearing(SurfaceWear.Street) },
            { "Rope", HouseMaterialLook.Painted(new Color(0.55f, 0.45f, 0.3f), 0.1f) },
            { "BoatPaint", HouseMaterialLook.Weathered(new Color(0.2f, 0.32f, 0.3f), 0.35f) },
            { "Reed", HouseMaterialLook.Painted(new Color(0.35f, 0.4f, 0.18f), 0.2f) },
            { "ReedHead", HouseMaterialLook.Painted(new Color(0.3f, 0.18f, 0.08f), 0.1f) },
            { "LilyPad", HouseMaterialLook.Painted(new Color(0.15f, 0.3f, 0.1f), 0.5f) },
            { "Water", HouseMaterialLook.Painted(new Color(0.08f, 0.12f, 0.1f), 0.95f) },
            { "Olive", HouseMaterialLook.Painted(new Color(0.3f, 0.36f, 0.22f), 0.25f) },
            { "Apple", HouseMaterialLook.Painted(new Color(0.6f, 0.08f, 0.05f), 0.5f) },
            { "Orange", HouseMaterialLook.Painted(new Color(0.8f, 0.4f, 0.05f), 0.4f) },
            { "Greens", HouseMaterialLook.Painted(new Color(0.2f, 0.4f, 0.1f), 0.3f) },
            { "Bark", HouseMaterialLook.ScannedOnModel(new Color(0.9f, 0.88f, 0.82f), PlaneBarkTextures, BarkMetresPerTile) },
            { "BarkAsh", HouseMaterialLook.ScannedOnModel(new Color(0.92f, 0.92f, 0.9f), "bark_ash", BarkMetresPerTile) },
            { "BarkBirch", HouseMaterialLook.ScannedOnModel(new Color(0.95f, 0.94f, 0.92f), "bark_birch", BarkMetresPerTile) },
            { "BarkDark", HouseMaterialLook.ScannedOnModel(new Color(0.85f, 0.8f, 0.75f), PineBarkTextures, BarkMetresPerTile) },
            { FoliageCards.LeafSlot, HouseMaterialLook.LeafCards(new Color(0.78f, 0.82f, 0.62f), LeafCardTextures) },
            { FoliageCards.LightLeafSlot, HouseMaterialLook.LeafCards(new Color(0.94f, 0.92f, 0.66f), LeafCardTextures) },
            // Late summer: a deep green beside the lighter ash and birch.
            { TreeCards.PlaneSlot, HouseMaterialLook.FlutteringLeafCards(new Color(0.8f, 0.82f, 0.7f), PlaneLeafCardTextures) },
            // Lighter and yellower than the planes, so the self-sown trees stand out between them.
            { TreeCards.AshSlot, HouseMaterialLook.FlutteringLeafCards(Color.white, AshLeafCardTextures) },
            { TreeCards.BirchSlot, HouseMaterialLook.FlutteringLeafCards(Color.white, BirchLeafCardTextures) },
            { FoliageCards.PineSlot, HouseMaterialLook.LeafCards(new Color(0.46f, 0.5f, 0.42f), LeafCardTextures) },
            { FoliageCards.WheatSlot, HouseMaterialLook.LeafCards(new Color(0.95f, 0.92f, 0.86f), WheatCardTextures) },
            { "Foliage", HouseMaterialLook.Painted(new Color(0.18f, 0.3f, 0.08f), 0.25f) },
            { "FoliageLight", HouseMaterialLook.Painted(new Color(0.3f, 0.4f, 0.12f), 0.25f) },
            { "FoliageAutumn", HouseMaterialLook.Painted(new Color(0.55f, 0.42f, 0.1f), 0.25f) },
            { "PineNeedles", HouseMaterialLook.Painted(new Color(0.12f, 0.22f, 0.08f), 0.2f) },
            { "Hedge", HouseMaterialLook.Painted(new Color(0.1f, 0.22f, 0.06f), 0.2f) },
            { "Wheat", HouseMaterialLook.Painted(new Color(0.72f, 0.6f, 0.3f), 0.2f) },
            { "Hay", HouseMaterialLook.Weathered(new Color(0.66f, 0.56f, 0.3f), 0.1f) },
            { "Wool", HouseMaterialLook.Plastered(new Color(0.8f, 0.77f, 0.7f), 0.05f) },
            { "Linen", HouseMaterialLook.Painted(new Color(0.82f, 0.8f, 0.74f), 0.1f) },
            { "LinenBlue", HouseMaterialLook.Painted(new Color(0.3f, 0.4f, 0.55f), 0.1f) },
            { "Soil", HouseMaterialLook.Scanned(new Color(0.9f, 0.85f, 0.8f), SoilTextures, SoilMetresPerTile) },
            { "Grass", HouseMaterialLook.Scanned(new Color(0.9f, 0.9f, 0.82f), GrassTextures, GrassMetresPerTile) },
            { "Gravel", HouseMaterialLook.Weathered(new Color(0.62f, 0.58f, 0.5f), 0.1f) },
        };

        // The boat moves: wood mapped in the world would slide over it. Its materials lie beside its prefab, so only those
        // that build_rowing_boat.py uses are listed.
        private static readonly Dictionary<string, HouseMaterialLook> BoatLooks = new Dictionary<string, HouseMaterialLook>
        {
            ["BoatPaint"] = Looks["BoatPaint"],
            ["Bronze"] = Looks["Bronze"],
            ["Shade"] = Looks["Shade"],
            ["Wood"] = HouseMaterialLook.ScannedOnModel(new Color(0.52f, 0.35f, 0.22f), DoorWoodTextures, WoodMetresPerTile),
            ["Timber"] = HouseMaterialLook.ScannedOnModel(new Color(0.84f, 0.75f, 0.58f), TimberTextures, WoodMetresPerTile),
        };

        [MenuItem("Stilargo/Build Canal Town Prefabs")]
        public static void BuildAll()
        {
            foreach ((string name, string script) in Models)
            {
                GameObject prefab = AssetsFor(name, script).LoadOrCreatePrefab();
                Debug.Log($"Built canal-town prefab {AssetDatabase.GetAssetPath(prefab)}");
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Rebuilds the kit-built buildings' prefabs after their models change, with the roof profile and chimney tops
        /// the town needs, without regenerating the shared <c>World.prefab</c>
        /// (batch: <c>-executeMethod Stilargo.Editor.World.CanalTownModelAssets.RebuildKitBuildings</c>).
        /// </summary>
        [MenuItem("Stilargo/Rebuild Kit Buildings")]
        public static void RebuildKitBuildings()
        {
            foreach (string name in KitBakedModels)
            {
                GameObject prefab = BakeBuilding(Prefab(name));
                Debug.Log($"Rebuilt kit building {AssetDatabase.GetAssetPath(prefab)}");
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Rebuilds the trees' prefabs and materials after their models change and lists them in the shared
        /// <c>World.prefab</c>, without regenerating it (batch: <c>-executeMethod Stilargo.Editor.World.CanalTownModelAssets.RebuildTrees</c>).
        /// </summary>
        [MenuItem("Stilargo/Rebuild Trees")]
        public static void RebuildTrees()
        {
            foreach ((string name, string script) in Models.Where(model => model.Script == TreeScript))
            {
                GameObject prefab = AssetsFor(name, script).LoadOrCreatePrefab();
                Debug.Log($"Rebuilt tree {AssetDatabase.GetAssetPath(prefab)}");
            }

            AssetDatabase.SaveAssets();
            // A new kind of tree needs its place in the shared list; nothing else in the prefab changes.
            WorldPrefabEdit.Apply(AssignProps);
        }

        /// <summary>
        /// Rebuilds the prefabs and materials of the props a century has worn down after their models change, without
        /// regenerating the shared <c>World.prefab</c>
        /// (batch: <c>-executeMethod Stilargo.Editor.World.CanalTownModelAssets.RebuildWornProps</c>).
        /// </summary>
        [MenuItem("Stilargo/Rebuild Worn Props")]
        public static void RebuildWornProps()
        {
            foreach ((string name, string script) in Models.Where(model => WornProps.Contains(model.Name)))
            {
                GameObject prefab = AssetsFor(name, script).LoadOrCreatePrefab();
                Debug.Log($"Rebuilt worn prop {AssetDatabase.GetAssetPath(prefab)}");
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Rebuilds the rowing boat's prefab after its model changed, without regenerating the shared <c>World.prefab</c>
        /// (batch: <c>-executeMethod Stilargo.Editor.World.CanalTownModelAssets.RebuildRowingBoat</c>).
        /// </summary>
        [MenuItem("Stilargo/Rebuild Rowing Boat")]
        public static void RebuildRowingBoat()
        {
            Debug.Log($"Rebuilt {AssetDatabase.GetAssetPath(Prefab(nameof(PropKind.RowingBoat)))}");
            AssetDatabase.SaveAssets();
        }

        /// <summary>Gives the spawner a model for every house style and landmark, and the canal's quay and bridge pieces.</summary>
        public static void AssignTo(CitySpawner spawner)
        {
            if (spawner == null)
            {
                throw new ArgumentNullException(nameof(spawner));
            }

            const string Buildings = "_buildingModels.";
            SerializedFields.Assign(spawner, Buildings + "_rowHouse", BakeBuilding(Prefab("RowHouse")));
            SerializedFields.Assign(spawner, Buildings + "_cornerHouse", BakeBuilding(Prefab("CornerHouse")));
            SerializedFields.Assign(spawner, Buildings + "_townhouse", BakeBuilding(Prefab("Townhouse")));
            SerializedFields.Assign(spawner, Buildings + "_detachedHome", BakeBuilding(Prefab("DetachedHome")));
            SerializedFields.Assign(spawner, Buildings + "_farmhouse", BakeBuilding(Prefab("Farmhouse")));
            SerializedFields.Assign(spawner, Buildings + "_workshop", BakeBuilding(Prefab("Workshop")));
            SerializedFields.Assign(spawner, Buildings + "_church", BakeBuilding(Prefab("Church")));
            SerializedFields.Assign(spawner, Buildings + "_school", BakeBuilding(Prefab("School")));
            SerializedFields.Assign(spawner, Buildings + "_tavern", BakeBuilding(Prefab("Tavern")));
            const string Canal = "_canalModels.";
            SerializedFields.Assign(spawner, Canal + "_quayWall", Prefab("QuayWall"));
            SerializedFields.Assign(spawner, Canal + "_quaySteps", Prefab("QuaySteps"));
            SerializedFields.Assign(spawner, Canal + "_bridge", WalkablePrefab("Bridge"));
            AssignRowHouseVariants(spawner);
            AssignProps(spawner);
        }

        /// <summary>Rebuilds every building's prefab, houses and landmarks, with all that is measured from its model.</summary>
        internal static void RebuildBuildings()
        {
            string[] others = { "RowHouse", "CornerHouse", "Townhouse", "DetachedHome", "Farmhouse", "Workshop", "Church", "School", "Tavern" };
            foreach (string name in others.Concat(RowHouseVariants.Select(variant => variant.Name)).Distinct())
            {
                BakeBuilding(Prefab(name));
            }
        }

        internal static GameObject BakeBuilding(GameObject prefab)
        {
            return WallProfileBaker.BakeInto(ChimneyTopsBaker.BakeInto(RoofProfileBaker.BakeInto(prefab)));
        }

        private static void AssignRowHouseVariants(CitySpawner spawner)
        {
            var serialized = new SerializedObject(spawner);
            SerializedProperty entries = serialized.FindProperty("_buildingModels._rowHouseVariants");
            entries.arraySize = RowHouseVariants.Length;
            for (int index = 0; index < RowHouseVariants.Length; index++)
            {
                (string name, float frontage, int storeys) = RowHouseVariants[index];
                SerializedProperty entry = entries.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("_prefab").objectReferenceValue = BakeBuilding(Prefab(name));
                entry.FindPropertyRelative("_frontageMetres").floatValue = frontage;
                entry.FindPropertyRelative("_storeys").intValue = storeys;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // One entry per PropKind; each kind is named after its prefab.
        private static void AssignProps(CitySpawner spawner)
        {
            PropKind[] kinds = (PropKind[])Enum.GetValues(typeof(PropKind));
            var serialized = new SerializedObject(spawner);
            SerializedProperty entries = serialized.FindProperty("_propModels._entries");
            entries.arraySize = kinds.Length;
            for (int index = 0; index < kinds.Length; index++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("_kind").enumValueIndex = (int)kinds[index];
                GameObject prefab = ScannedPropAssets.TryPrefab(kinds[index], out GameObject scanned) ? scanned : Prefab(kinds[index].ToString());
                entry.FindPropertyRelative("_prefab").objectReferenceValue = prefab;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // The NavMesh is baked at runtime, which can only read meshes imported with read access.
        private static GameObject WalkablePrefab(string name)
        {
            GameObject prefab = Prefab(name);
            var importer = (ModelImporter)AssetImporter.GetAtPath($"Assets/_Project/Art/Models/{name}/{name}.fbx");
            if (!importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }

            return prefab;
        }

        private static GameObject Prefab(string name)
        {
            string script = Models.Single(model => model.Name == name).Script;
            return AssetsFor(name, script).LoadOrCreatePrefab();
        }

        private static BlenderHouseAssets AssetsFor(string name, string script)
        {
            if (WornProps.Contains(name))
            {
                IReadOnlyDictionary<string, HouseMaterialLook> looks = ModelSlots.LooksOf($"Assets/_Project/Art/Models/{name}/{name}.fbx", script, RemainsLooks.For);
                return new BlenderHouseAssets(name, script, looks, RemainsLooks.MaterialFolder);
            }

            if (name == nameof(PropKind.RowingBoat))
            {
                return new BlenderHouseAssets(name, script, BoatLooks);
            }

            return KitBakedModels.Contains(name)
                ? new BlenderHouseAssets(name, script, BakedBuildingLooks.For(name))
                : new BlenderHouseAssets(name, script, Looks, MaterialFolder);
        }
    }
}
