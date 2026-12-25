using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Stilargo.Editor.Rendering;
using Stilargo.Editor.World.Remains;
using Stilargo.Gameplay.Rendering;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// Turns the climbers and grasses (<c>Tools/Art/build_climber_patches.py</c>, <c>build_meadow.py</c>) into meshes and
    /// materials that can be drawn in batches, lists them in the <see cref="GrowthCatalogue"/>, and records on every
    /// building prefab where its bare walls are (batch: <c>-executeMethod Stilargo.Editor.World.GrowthAssets.Rebuild</c>).
    /// </summary>
    public static class GrowthAssets
    {
        /// <summary>The import rules for town models leave these alone: their cards and wind colours must arrive whole.</summary>
        public static readonly string[] ModelFolders = { "Assets/_Project/Art/Models/Climbers/", "Assets/_Project/Art/Models/Meadow/" };

        private const string WorldFolder = "Assets/_Project/World";
        private const string GrowthFolder = WorldFolder + "/Growth";
        private const string MeshFolder = GrowthFolder + "/Meshes";
        private const string ResourceFolder = GrowthFolder + "/Resources";
        private const string MaterialFolder = "GrowthMaterials";
        private const string Scripts = "Tools/Art/build_climber_patches.py, build_meadow.py";
        private const string DuckweedPath = "Assets/_Project/Art/Textures/duckweed/duckweed_albedo.png";
        private const string LevelMark = "_LOD";
        private const string CardsMark = "Cards";
        private const float BarkMetresPerTile = 0.8f;

        // Lit by the lamp it circles, which is too close to it to light it in the picture.
        private const float MothNits = 9000f;

        private static readonly Dictionary<string, HouseMaterialLook> Looks = new Dictionary<string, HouseMaterialLook>
        {
            { "IvyStem", HouseMaterialLook.ScannedOnModel(new Color(0.8f, 0.74f, 0.66f), "pine_bark", BarkMetresPerTile) },
            { "ClimberMass", HouseMaterialLook.Baked("climber_mass") },
            // The leaves come out of the sheets a clean garden green; the town's are dusty and old.
            { "ClimberLeaf", HouseMaterialLook.FlutteringLeafCards(new Color(0.86f, 0.78f, 0.66f), "climber_cards") },
            { "ClimberLeafBronze", HouseMaterialLook.FlutteringLeafCards(new Color(0.62f, 0.7f, 0.6f), "climber_cards_bronze") },
            { "MeadowCard", HouseMaterialLook.FlutteringLeafCards(new Color(0.9f, 0.88f, 0.78f), "meadow_cards") },
        };

        [MenuItem("Stilargo/Rebuild Growth")]
        public static void Rebuild()
        {
            EnsureFolder(WorldFolder, "Growth");
            EnsureFolder(GrowthFolder, "Meshes");
            EnsureFolder(GrowthFolder, "Resources");
            List<PlantKind> kinds = ModelPaths().Select(BuildKind).ToList();
            SaveCatalogue(kinds);
            CanalTownModelAssets.RebuildBuildings();
            AssetDatabase.SaveAssets();
            foreach (PlantKind kind in kinds)
            {
                Debug.Log($"Growth {kind.Name}: {string.Join(" / ", kind.Levels.Select(TrianglesOf))} triangles.");
            }
        }

        /// <summary>
        /// Everything that grows, after a change of models or colours: trees, climbers, grass, the ground and the plants
        /// among the remains (batch: <c>-executeMethod Stilargo.Editor.World.GrowthAssets.RebuildAll</c>).
        /// </summary>
        [MenuItem("Stilargo/Rebuild All Growth")]
        public static void RebuildAll()
        {
            CanalTownModelAssets.RebuildTrees();
            Rebuild();
            CityLookAssets.RebuildGround();
            RemainsAssets.RefreshPlantColours();
        }

        private static IEnumerable<string> ModelPaths()
        {
            string[] folders = ModelFolders.Select(folder => folder.TrimEnd('/')).Where(AssetDatabase.IsValidFolder).ToArray();
            return AssetDatabase.FindAssets("t:Model", folders).Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal);
        }

        private static PlantKind BuildKind(string modelPath)
        {
            string plant = Path.GetFileNameWithoutExtension(modelPath);
            AssetDatabase.ImportAsset(modelPath, ImportAssetOptions.ForceUpdate);
            GameObject model = ModelSlots.Import(modelPath, Scripts, MaterialFolder, slot => Looks.TryGetValue(slot, out HouseMaterialLook look)
                ? look
                : throw new InvalidOperationException($"{modelPath} has a slot '{slot}' without a look in {nameof(GrowthAssets)}."));
            MeshFilter[] parts = model.GetComponentsInChildren<MeshFilter>();
            List<MeshFilter[]> levels = LevelsOf(parts);
            Material[] materials = levels[0].SelectMany(part => part.GetComponent<MeshRenderer>().sharedMaterials).ToArray();
            foreach (Material material in materials)
            {
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
            }

            Mesh[] meshes = levels.Select((level, index) => SaveMesh(Combine(model.transform, level), $"{plant}{LevelMark}{index}")).ToArray();
            return new PlantKind(plant, meshes, materials);
        }

        // Grass has a mesh per level; a climber is a closed shell, with leaf cards over it close by.
        private static List<MeshFilter[]> LevelsOf(MeshFilter[] parts)
        {
            MeshFilter[] numbered = parts.Where(part => part.name.Contains(LevelMark)).OrderBy(part => part.name, StringComparer.Ordinal).ToArray();
            if (numbered.Length > 0)
            {
                return numbered.Select(part => new[] { part }).ToList();
            }

            MeshFilter[] shell = parts.Where(part => !part.name.EndsWith(CardsMark, StringComparison.Ordinal)).ToArray();
            MeshFilter[] cards = parts.Except(shell).ToArray();
            return new List<MeshFilter[]> { shell.Concat(cards).ToArray(), shell };
        }

        private static Mesh Combine(Transform root, IEnumerable<MeshFilter> parts)
        {
            CombineInstance[] pieces = parts.SelectMany(part => Enumerable.Range(0, part.sharedMesh.subMeshCount).Select(submesh => new CombineInstance
            {
                mesh = part.sharedMesh,
                subMeshIndex = submesh,
                transform = root.worldToLocalMatrix * part.transform.localToWorldMatrix
            })).ToArray();
            var combined = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            combined.CombineMeshes(pieces, mergeSubMeshes: false, useMatrices: true);
            combined.RecalculateBounds();
            return combined;
        }

        private static Mesh SaveMesh(Mesh mesh, string meshName)
        {
            string path = $"{MeshFolder}/{meshName}.asset";
            mesh.name = meshName;
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            EditorUtility.CopySerialized(mesh, existing);
            return existing;
        }

        private static Material SavePlain(string materialName, Color colour, Color glowNits)
        {
            string path = $"{GrowthFolder}/{materialName}.mat";
            Material plain = HdrpMaterials.CreateLit(colour);
            if (glowNits.maxColorComponent > 0f)
            {
                HdrpMaterials.SetEmission(plain, glowNits);
            }

            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(plain, path);
                return plain;
            }

            existing.shader = plain.shader;
            existing.CopyPropertiesFromMaterial(plain);
            existing.shaderKeywords = plain.shaderKeywords;
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static void SaveCatalogue(IEnumerable<PlantKind> kinds)
        {
            string path = $"{ResourceFolder}/{GrowthCatalogue.ResourceName}.asset";
            var catalogue = AssetDatabase.LoadAssetAtPath<GrowthCatalogue>(path);
            if (catalogue == null)
            {
                catalogue = ScriptableObject.CreateInstance<GrowthCatalogue>();
                AssetDatabase.CreateAsset(catalogue, path);
            }

            catalogue.Fill(kinds, AssetDatabase.LoadAssetAtPath<Texture2D>(DuckweedPath));
            catalogue.Colour(
                SavePlain("FallingLeaf", new Color(0.62f, 0.47f, 0.2f), Color.black),
                SavePlain("Moth", new Color(0.75f, 0.7f, 0.6f), new Color(1f, 0.82f, 0.55f) * MothNits),
                SavePlain("Feathers", new Color(0.1f, 0.1f, 0.11f), Color.black));
            EditorUtility.SetDirty(catalogue);
        }

        private static long TrianglesOf(Mesh mesh)
        {
            return Enumerable.Range(0, mesh.subMeshCount).Sum(submesh => (long)mesh.GetIndexCount(submesh)) / 3;
        }

        private static void EnsureFolder(string parent, string folder)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{folder}"))
            {
                AssetDatabase.CreateFolder(parent, folder);
            }
        }
    }
}
