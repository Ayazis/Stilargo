using Stilargo.Core.City;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// House 1 after a century (<c>Tools/Art/build_house_1_ruin.py</c>, <c>docs/post-apocalyptic-look-plan.md</c>) as a
    /// prefab, with a ruin's baked-building looks (<see cref="BakedBuildingLooks.ForRuin"/>). It is the showcase house.
    /// </summary>
    public static class House1RuinAssets
    {
        private const string Model = "House1Ruin";

        // The wall-foot decal starts at the plinth (metres, model space; its hard wall-side edge hides against the walls)
        // and fades out past the soil banked against them (StreetDetail.json's wallFootReachMetres covers the bank's
        // 0.9-1.7 m reach), so the soil blends into the street instead of ending on it.
        private const float PlinthHalfWidthMetres = 3.49f;
        private const float PlinthHalfDepthMetres = 3.69f;

        public static GameObject LoadOrCreatePrefab()
        {
            return new BlenderHouseAssets(Model, "Tools/Art/build_house_1_ruin.py", BakedBuildingLooks.ForRuin(Model))
                .WithWallFootOutline(WallFootOutline())
                .LoadOrCreatePrefab();
        }

        private static Footprint WallFootOutline()
        {
            return new Footprint(-PlinthHalfWidthMetres, -PlinthHalfDepthMetres, PlinthHalfWidthMetres, PlinthHalfDepthMetres);
        }

        /// <summary>
        /// Re-applies the ruin's materials and prefab after the model or its looks change, without regenerating the
        /// shared <c>World.prefab</c> (batch: <c>-executeMethod Stilargo.Editor.World.House1RuinAssets.Rebuild</c>).
        /// </summary>
        [MenuItem("Stilargo/Rebuild House 1 Ruin")]
        public static void Rebuild()
        {
            LoadOrCreatePrefab();
            AssetDatabase.SaveAssets();
        }
    }
}
