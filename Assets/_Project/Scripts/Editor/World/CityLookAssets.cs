using System;
using Stilargo.Editor.Rendering;
using Stilargo.Gameplay.City;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// Builds the placeholder materials the generated city's ground and open spaces are dressed in and wires them
    /// into a <see cref="CitySpawner"/>. Buildings, quays and bridges carry their own materials
    /// (<see cref="CanalTownModelAssets"/>). Materials are rewritten on every run so colour changes here reach the
    /// existing assets.
    /// </summary>
    public static class CityLookAssets
    {
        private const string Root = "Assets/_Project/World";
        private const string CobbleTextures = "cobblestone_pavement";
        private const float CobbleMetresPerTile = 3f;

        private static readonly Color GroundTint = new Color(0.95f, 0.9f, 0.82f);

        // Squares, yards and park kerbs are a CC0 scan of worn setts (Poly Haven cobblestone_floor_08). The scan is
        // pale and glossy, so it is tinted down to just above the street cobble and mirrors less of the blue sky.
        // Large dirt patches over it hide the repeat; their tile is no multiple of the paving's.
        private const string PavingTextures = "cobblestone_floor_08";
        private const float PavingMetresPerTile = 2.6f;
        private const float PavingMaxSmoothness = 0.25f;
        private const string DirtDetailMap = "wear_detail";
        private const float DirtMetresPerTile = 17f;
        private static readonly Color PavingTint = new Color(0.74f, 0.7f, 0.65f);

        // The canal and pond beds: wet silt seen through the HDRP water, so only slightly glossy.
        private const float WaterBedSmoothness = 0.3f;
        private static readonly Color WaterColor = new Color(0.07f, 0.17f, 0.19f);

        // Lawns and field earth are CC0 scans (ambientCG Grass004, Poly Haven farm_soil), tinted near white.
        private const string GrassTextures = "Grass004";
        private const float GrassMetresPerTile = 2.5f;
        private const string SoilTextures = "farm_soil";
        private const float SoilMetresPerTile = 2f;
        private static readonly Color SoilTint = new Color(0.9f, 0.85f, 0.8f);

        // In the abandoned streets the dirt (ambientCG Ground103, CC0) is grey-brown, tinted to just darker than the
        // cobbles. The grass keeps nearly its full brightness: by lamp and moonlight a dull lawn is a black one.
        private const string DirtTextures = "Ground103";
        private const float DirtScanMetresPerTile = 2.3f;
        private const float DirtMaxSmoothness = 0.5f;
        private static readonly Color DirtTint = new Color(0.76f, 0.8f, 0.87f);
        private static readonly Color WornGrassTint = new Color(0.98f, 0.97f, 0.76f);

        /// <summary>The ground of the whole map; the wear mask is laid in when the town is built.</summary>
        private static Material WornGroundMaterial()
        {
            Material layered = HdrpMaterials.CreateLayeredGround(new[]
            {
                new SurfaceLayer(CobbleTextures, GroundTint, CobbleMetresPerTile),
                new SurfaceLayer(PavingTextures, PavingTint, PavingMetresPerTile) { MaxSmoothness = PavingMaxSmoothness },
                new SurfaceLayer(DirtTextures, DirtTint, DirtScanMetresPerTile) { MaxSmoothness = DirtMaxSmoothness },
                new SurfaceLayer(GrassTextures, WornGrassTint, GrassMetresPerTile)
            });
            HdrpMaterials.MakeWeatheredGround(layered);
            string path = $"{Root}/WornGround.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(layered, path);
                return layered;
            }

            existing.shader = layered.shader;
            existing.CopyPropertiesFromMaterial(layered);
            existing.shaderKeywords = layered.shaderKeywords;
            EditorUtility.SetDirty(existing);
            return existing;
        }

        /// <summary>Puts the puddle shader on the worn ground as it is, without reading its scans again.</summary>
        internal static void RefreshGroundWear()
        {
            var ground = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/WornGround.mat");
            if (ground == null)
            {
                throw new InvalidOperationException($"{Root}/WornGround.mat is missing. Run Stilargo → Rebuild Ground.");
            }

            HdrpMaterials.MakeWeatheredGround(ground);
            EditorUtility.SetDirty(ground);
        }

        public static Material GroundMaterial()
        {
            Material material = LoadOrCreateMaterial("Ground", GroundTint);
            HdrpMaterials.ApplyTriplanarTextures(material, SurfaceTextures.Load(CobbleTextures), CobbleMetresPerTile);
            return material;
        }

        /// <summary>
        /// Rewrites the worn ground's material alone (batch:
        /// <c>-executeMethod Stilargo.Editor.World.CityLookAssets.RebuildGround</c>).
        /// </summary>
        [MenuItem("Stilargo/Rebuild Ground")]
        public static void RebuildGround()
        {
            Material ground = WornGroundMaterial();
            AssetDatabase.SaveAssets();
            Debug.Log($"Rebuilt ground {AssetDatabase.GetAssetPath(ground)}");
        }

        public static void Dress(CitySpawner spawner)
        {
            if (spawner == null)
            {
                throw new ArgumentNullException(nameof(spawner));
            }

            AssignLandmarkMaterials(spawner);
        }

        /// <summary>
        /// Rewrites the paving material after its look changes, without regenerating the shared <c>World.prefab</c>
        /// (batch: <c>-executeMethod Stilargo.Editor.World.CityLookAssets.RebuildPaving</c>).
        /// </summary>
        [MenuItem("Stilargo/Rebuild Paving")]
        public static void RebuildPaving()
        {
            Material paving = PavingMaterial();
            AssetDatabase.SaveAssets();
            Debug.Log($"Rebuilt paving {AssetDatabase.GetAssetPath(paving)}");
        }

        private static Material PavingMaterial()
        {
            Material material = ScannedMaterial("LandmarkStone", PavingTint, PavingTextures, PavingMetresPerTile);
            HdrpMaterials.LimitSmoothness(material, PavingMaxSmoothness);
            HdrpMaterials.SetDetail(material, SurfaceTextures.LoadDetailMap(DirtDetailMap), PavingMetresPerTile / DirtMetresPerTile);
            return material;
        }

        /// <summary>Placeholder landmark materials; each can be swapped for an authored PBR material on the prefab.</summary>
        private static void AssignLandmarkMaterials(CitySpawner spawner)
        {
            const string Field = "_landmarkMaterials.";
            SerializedFields.Assign(spawner, Field + "_stone", PavingMaterial());
            SerializedFields.Assign(spawner, Field + "_wornGround", WornGroundMaterial());
            SerializedFields.Assign(spawner, Field + "_water", KitMaterial("Water", WaterColor, WaterBedSmoothness));
            SerializedFields.Assign(spawner, Field + "_wood", ScannedMaterial("LandmarkSoil", SoilTint, SoilTextures, SoilMetresPerTile));
        }

        private static Material ScannedMaterial(string name, Color tint, string textureSet, float metresPerTile)
        {
            Material material = LoadOrCreateMaterial(name, tint);
            HdrpMaterials.ApplyTriplanarTextures(material, SurfaceTextures.Load(textureSet), metresPerTile);
            return material;
        }

        private static Material LoadOrCreateMaterial(string name, Color color)
        {
            string path = $"{Root}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = HdrpMaterials.CreateLit(color);
                AssetDatabase.CreateAsset(material, path);
            }

            HdrpMaterials.SetLitColor(material, color);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material KitMaterial(string name, Color color, float smoothness)
        {
            Material material = LoadOrCreateMaterial($"Kit{name}", color);
            HdrpMaterials.SetSmoothness(material, smoothness);
            return material;
        }

    }
}
