using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using Stilargo.Gameplay.City;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// The town houses that stand as ruins (<c>Tools/Art/build_ruined_street_houses.py</c>, docs/city-visual-upgrade-plan.md
    /// section 8) as prefabs. A ruin and its mirror image share their sheets and materials, which are named after the first.
    /// </summary>
    public static class StreetRuinAssets
    {
        private const string Script = "Tools/Art/build_ruined_street_houses.py";
        private const string Entries = "_ruinedHouseModels._entries";

        // How far the outer walls stand past the plot (metres): the rubble at their foot would be taken for walls.
        private const float FreeWallPastPlotMetres = 0.2f;
        private const float PartyWallPastPlotMetres = 0.05f;
        private const float DepthMetres = 8f;
        private const int LowStoreys = 2;
        private const int MostStoreys = 9;

        // In the order in which plots of one size get them, so mirror images only stand side by side where they fell together.
        private static readonly Ruin[] Ruins =
        {
            new Ruin("CornerHouseRuinA", 8f, FreeCorner.Left),
            new Ruin("CornerHouseRuinC", 8f, FreeCorner.Left),
            new Ruin("CornerHouseRuinD", 8f, FreeCorner.Right) { Sheets = "CornerHouseRuinC" },
            new Ruin("CornerHouseRuinB", 8f, FreeCorner.Right) { Sheets = "CornerHouseRuinA" },
            new Ruin("RowRuinMidA", 8f) { MinStoreys = LowStoreys + 1 },
            new Ruin("RowRuinMidB", 8f) { MinStoreys = LowStoreys + 1, Sheets = "RowRuinMidA" },
            new Ruin("RowRuinLowA", 8f) { MaxStoreys = LowStoreys },
            new Ruin("RowRuinLowB", 8f) { MaxStoreys = LowStoreys, Sheets = "RowRuinLowA" },
            new Ruin("RowRuinWideA", 10f) { MinStoreys = LowStoreys + 1 },
            new Ruin("RowRuinWideB", 10f) { MinStoreys = LowStoreys + 1, Sheets = "RowRuinWideA" },
            new Ruin("RowRuinWideLowA", 10f) { MaxStoreys = LowStoreys },
            new Ruin("RowRuinWideLowB", 10f) { MaxStoreys = LowStoreys, Sheets = "RowRuinWideLowA" },
            new Ruin("RowRuinNarrowA", 6f),
            new Ruin("RowRuinNarrowB", 6f) { Sheets = "RowRuinNarrowA" },
        };

        /// <summary>
        /// Rebuilds the ruins after their models change and lists them in the shared <c>World.prefab</c>, without
        /// regenerating it (batch: <c>-executeMethod Stilargo.Editor.World.StreetRuinAssets.Rebuild</c>).
        /// </summary>
        [MenuItem("Stilargo/Rebuild Street Ruins")]
        public static void Rebuild()
        {
            WorldPrefabEdit.Apply(AssignTo);
        }

        public static void AssignTo(CitySpawner spawner)
        {
            if (spawner == null)
            {
                throw new ArgumentNullException(nameof(spawner));
            }

            var serialized = new SerializedObject(spawner);
            SerializedProperty entries = serialized.FindProperty(Entries);
            entries.arraySize = Ruins.Length;
            for (int index = 0; index < Ruins.Length; index++)
            {
                Ruin ruin = Ruins[index];
                SerializedProperty entry = entries.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("_prefab").objectReferenceValue = PrefabOf(ruin);
                entry.FindPropertyRelative("_style").enumValueIndex = (int)ruin.Style;
                entry.FindPropertyRelative("_frontageMetres").floatValue = ruin.FrontageMetres;
                entry.FindPropertyRelative("_depthMetres").floatValue = DepthMetres;
                entry.FindPropertyRelative("_fallenCorner").enumValueIndex = (int)ruin.FallenCorner;
                entry.FindPropertyRelative("_minStoreys").intValue = ruin.MinStoreys;
                entry.FindPropertyRelative("_maxStoreys").intValue = ruin.MaxStoreys;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject PrefabOf(Ruin ruin)
        {
            IReadOnlyDictionary<string, HouseMaterialLook> ruinLooks = BakedBuildingLooks.ForRuin(ruin.Sheets);
            IReadOnlyDictionary<string, HouseMaterialLook> looks =
                ModelSlots.LooksOf($"Assets/_Project/Art/Models/{ruin.Name}/{ruin.Name}.fbx", Script, slot => LookOf(ruinLooks, slot));
            GameObject prefab = new BlenderHouseAssets(ruin.Name, Script, looks, ruin.Sheets).WithWallFootOutline(ruin.Walls()).LoadOrCreatePrefab();
            Debug.Log($"Built street ruin {AssetDatabase.GetAssetPath(prefab)}");
            return CanalTownModelAssets.BakeBuilding(prefab);
        }

        private static HouseMaterialLook LookOf(IReadOnlyDictionary<string, HouseMaterialLook> looks, string slot)
        {
            return looks.TryGetValue(slot, out HouseMaterialLook look) ? look : throw new InvalidOperationException($"{Script} uses a slot '{slot}' that ruins have no look for.");
        }

        private sealed class Ruin
        {
            private const float Half = 0.5f;

            public Ruin(string name, float frontageMetres, FreeCorner fallenCorner = FreeCorner.None)
            {
                Name = name;
                Sheets = name;
                FrontageMetres = frontageMetres;
                FallenCorner = fallenCorner;
            }

            public string Name { get; }

            /// <summary>The model its sheets and materials are named after: itself, or the one it mirrors.</summary>
            public string Sheets { get; set; }

            public float FrontageMetres { get; }

            public FreeCorner FallenCorner { get; }

            public int MinStoreys { get; set; } = 1;

            public int MaxStoreys { get; set; } = StreetRuinAssets.MostStoreys;

            public HouseStyle Style => FallenCorner == FreeCorner.None ? HouseStyle.Row : HouseStyle.Corner;

            // The front faces +Z, so its left end seen from the street lies at +X. A row house looks on its garden at the
            // back; a corner house has neighbours there and on the side away from its corner.
            public Footprint Walls()
            {
                float side = FrontageMetres * Half;
                float end = DepthMetres * Half;
                float left = side + (FallenCorner == FreeCorner.Left ? FreeWallPastPlotMetres : PartyWallPastPlotMetres);
                float right = side + (FallenCorner == FreeCorner.Right ? FreeWallPastPlotMetres : PartyWallPastPlotMetres);
                float back = end + (Style == HouseStyle.Row ? FreeWallPastPlotMetres : PartyWallPastPlotMetres);
                return new Footprint(-right, -back, left, end + FreeWallPastPlotMetres);
            }
        }
    }
}
