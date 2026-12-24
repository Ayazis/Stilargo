using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using Stilargo.Editor.Rendering;
using Stilargo.Gameplay.City;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// Turns a Blender-built house FBX into a prefab: each material slot the Blender script names is remapped to an
    /// HDRP material in the house's own folder. Textured looks get their texture set projected in world space so
    /// surfaces are not flat colour; everything else is a plain placeholder that can be swapped for an authored material.
    /// </summary>
    public sealed class BlenderHouseAssets
    {
        private const string WorldRoot = "Assets/_Project/World";
        private const string TextureRoot = "Assets/_Project/Art/Textures";
        private const string WearDetailMap = "wear_detail";

        // Model points below this height count as standing on the ground when the footprint is measured.
        private const float GroundLevelMetres = 0.02f;

        // The grime is painted at about house scale, so dirt patches and run-off don't visibly repeat across a facade.
        private const float WearMetresPerTile = 5f;

        // Leaf coverage below this is cut away; the texture's mipmaps keep the same coverage at this threshold.
        private const float LeafAlphaCutoff = 0.45f;

        private readonly string _name;
        private string _modelPath;
        private readonly string _blenderScript;
        private readonly IReadOnlyDictionary<string, HouseMaterialLook> _looks;
        private readonly string _materialFolder;
        private Footprint? _wallFootOutline;

        /// <param name="materialFolder">
        /// Folder under <c>World</c> for the materials, shared by models that use the same slot names; null keeps them
        /// next to the prefab.
        /// </param>
        public BlenderHouseAssets(string name, string blenderScript, IReadOnlyDictionary<string, HouseMaterialLook> looks,
            string materialFolder = null)
        {
            _name = name;
            _materialFolder = materialFolder;
            _modelPath = $"Assets/_Project/Art/Models/{name}/{name}.fbx";
            _blenderScript = blenderScript;
            _looks = looks;
        }

        private string Root => $"{WorldRoot}/{_name}";

        /// <summary>
        /// For a model whose ground round its walls is part of it, such as a ruin's soil bank and rubble, which would be
        /// mistaken for its walls: its footprint is <paramref name="outline"/> (model space) instead of measured, the line
        /// the wall-foot decal fades out from, so it can blend the model's own ground into the street.
        /// </summary>
        public BlenderHouseAssets WithWallFootOutline(Footprint outline)
        {
            _wallFootOutline = outline;
            return this;
        }

        private string MaterialRoot => _materialFolder == null ? Root : $"{WorldRoot}/{_materialFolder}";

        /// <summary>For a model that shares a folder with its siblings instead of having one of its own name.</summary>
        public BlenderHouseAssets FromModel(string modelPath)
        {
            _modelPath = modelPath;
            return this;
        }

        /// <summary>Remaps the model's material slots without making a prefab from it.</summary>
        public void ImportMaterials()
        {
            EnsureFolder();
            RemapMaterials();
        }

        /// <summary>
        /// Puts the wear shader, and the scan it goes over, on the materials that have one, without touching the model's
        /// import settings, its prefab or the textures. Materials that don't exist yet are left to a full build.
        /// </summary>
        /// <returns>How many materials were changed.</returns>
        public int RefreshWear()
        {
            int refreshed = 0;
            foreach (KeyValuePair<string, HouseMaterialLook> look in _looks)
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialRoot}/{look.Key}.mat");
                if (look.Value.Wear == SurfaceWear.None || material == null)
                {
                    continue;
                }

                HdrpMaterials.MakePlain(material);
                if (look.Value.Mapping == SurfaceMapping.Projected && look.Value.IsTextured)
                {
                    HdrpMaterials.SetLitColor(material, look.Value.Color);
                    SurfaceTextures scan = SurfaceTextures.LoadAsImported($"{TextureRoot}/{look.Value.TextureSet}/", look.Value.TextureSet, ".jpg");
                    HdrpMaterials.ApplyTriplanarTextures(material, scan, look.Value.MetresPerTile);
                }

                HdrpMaterials.MakeWeathered(material, look.Value.Wear);
                EditorUtility.SetDirty(material);
                refreshed++;
            }

            return refreshed;
        }

        public GameObject LoadOrCreatePrefab()
        {
            EnsureFolder();
            RemapMaterials();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(_modelPath);
            if (model == null)
            {
                throw MissingModel();
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = _name;
            // A building gets the footprint of its walls; a prop (a tree, a lamp post) has no walls, so none.
            if (_wallFootOutline.HasValue)
            {
                instance.AddComponent<BuildingFootprint>().Assign(_wallFootOutline.Value);
            }
            else if (GroundFootprint.TryFind(GroundPoints(instance), out Footprint footprint))
            {
                instance.AddComponent<BuildingFootprint>().Assign(footprint);
            }
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, $"{Root}/{_name}.prefab");
            UnityEngine.Object.DestroyImmediate(instance);
            return prefab;
        }

        // The model's points at ground level (in its own space), from every mesh, for GroundFootprint to find the walls.
        // A ruin's weeds root along the wall foot in rows that could pass for a wall, so their points are left out.
        private static List<(float X, float Z)> GroundPoints(GameObject instance)
        {
            var groundPoints = new List<(float X, float Z)>();
            foreach (MeshFilter filter in instance.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null)
                {
                    continue;
                }

                Matrix4x4 toModel = instance.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                Vector3[] vertices = mesh.vertices;
                foreach (int index in BuildingVertices(mesh, filter.GetComponent<Renderer>()))
                {
                    Vector3 point = toModel.MultiplyPoint3x4(vertices[index]);
                    if (point.y < GroundLevelMetres)
                    {
                        groundPoints.Add((point.x, point.z));
                    }
                }
            }

            return groundPoints;
        }

        // Every vertex of a mesh without overgrowth; with it, those of every sub-mesh but its own.
        private static IEnumerable<int> BuildingVertices(Mesh mesh, Renderer renderer)
        {
            Material[] slots = renderer == null ? new Material[0] : renderer.sharedMaterials;
            if (!Array.Exists(slots, IsOvergrowth))
            {
                for (int index = 0; index < mesh.vertexCount; index++)
                {
                    yield return index;
                }

                yield break;
            }

            var used = new HashSet<int>();
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                if (submesh >= slots.Length || !IsOvergrowth(slots[submesh]))
                {
                    used.UnionWith(mesh.GetIndices(submesh));
                }
            }

            foreach (int index in used)
            {
                yield return index;
            }
        }

        private static bool IsOvergrowth(Material slot)
        {
            return slot != null && WildPlants.IsOvergrowth(slot.name);
        }

        private void RemapMaterials()
        {
            if (!(AssetImporter.GetAtPath(_modelPath) is ModelImporter importer))
            {
                throw MissingModel();
            }

            var textureSets = new Dictionary<string, SurfaceTextures>();
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.addCollider = false;
            RemoveStaleRemaps(importer);
            foreach (KeyValuePair<string, HouseMaterialLook> look in _looks)
            {
                Material material = LoadOrCreateMaterial(look.Key, look.Value);
                if (look.Value.IsTextured)
                {
                    ApplyTextures(material, look.Value, LoadCached(textureSets, look.Value));
                    ApplyWear(material, look.Value);
                }

                if (look.Value.IsSeeThrough)
                {
                    HdrpMaterials.MakeTransparent(material, look.Value.Opacity);
                }

                HdrpMaterials.MakeWeathered(material, look.Value.Wear);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), look.Key), material);
            }

            importer.SaveAndReimport();
        }

        // A rebuilt model can drop slots (a building moved to a baked sheet): their old materials must not stay
        // referenced from the import settings, or they could never be deleted.
        private void RemoveStaleRemaps(ModelImporter importer)
        {
            var stale = new List<AssetImporter.SourceAssetIdentifier>();
            foreach (KeyValuePair<AssetImporter.SourceAssetIdentifier, UnityEngine.Object> remap in importer.GetExternalObjectMap())
            {
                if (remap.Key.type == typeof(Material) && !_looks.ContainsKey(remap.Key.name))
                {
                    stale.Add(remap.Key);
                }
            }

            foreach (AssetImporter.SourceAssetIdentifier identifier in stale)
            {
                importer.RemoveRemap(identifier);
            }
        }

        private static void ApplyWear(Material material, HouseMaterialLook look)
        {
            Texture2D wear = look.IsWorn ? SurfaceTextures.LoadDetailMap(WearDetailMap) : null;
            HdrpMaterials.SetDetail(material, wear, look.MetresPerTile / WearMetresPerTile);
        }

        private static void ApplyTextures(Material material, HouseMaterialLook look, SurfaceTextures textures)
        {
            switch (look.Mapping)
            {
                case SurfaceMapping.Projected:
                    HdrpMaterials.ApplyTriplanarTextures(material, textures, look.MetresPerTile);
                    return;
                case SurfaceMapping.ProjectedOnModel:
                    HdrpMaterials.ApplyObjectTriplanarTextures(material, textures, look.MetresPerTile);
                    return;
                case SurfaceMapping.MetricUvRelief:
                    ApplyRelief(material, look, textures);
                    return;
                case SurfaceMapping.MetricUv:
                    HdrpMaterials.ApplyMetricUvTextures(material, textures, look.MetresPerTile);
                    return;
                case SurfaceMapping.ScannedFoliage:
                    HdrpMaterials.ApplyUvTextures(material, textures);
                    HdrpMaterials.MakeDoubleSided(material);
                    return;
                case SurfaceMapping.LeafCards:
                    HdrpMaterials.ApplyUvTextures(material, textures);
                    HdrpMaterials.MakeFoliageCards(material, LeafAlphaCutoff);
                    return;
                case SurfaceMapping.FlutteringLeafCards:
                    HdrpMaterials.MakeStill(material);
                    HdrpMaterials.ApplyUvTextures(material, textures);
                    HdrpMaterials.MakeFoliageCards(material, LeafAlphaCutoff);
                    HdrpMaterials.MakeFluttering(material);
                    return;
                case SurfaceMapping.UniqueUv:
                    HdrpMaterials.ApplyUvTextures(material, textures);
                    return;
                default:
                    throw new ArgumentOutOfRangeException(nameof(look), look.Mapping, "Unknown surface mapping.");
            }
        }

        private static void ApplyRelief(Material material, HouseMaterialLook look, SurfaceTextures textures)
        {
            if (!textures.HasHeight)
            {
                throw new InvalidOperationException($"Texture set '{look.TextureSet}' needs a height map for parallax.");
            }

            HdrpMaterials.ApplyMetricUvTextures(material, textures, look.MetresPerTile);
            HdrpMaterials.ApplyParallax(material, textures.Height, look.ParallaxCentimetres);
        }

        private static SurfaceTextures LoadCached(Dictionary<string, SurfaceTextures> loaded, HouseMaterialLook look)
        {
            if (!loaded.TryGetValue(look.TextureSet, out SurfaceTextures textures))
            {
                textures = LoadTextureSet(look);
                loaded.Add(look.TextureSet, textures);
            }

            return textures;
        }

        private static SurfaceTextures LoadTextureSet(HouseMaterialLook look)
        {
            switch (look.Mapping)
            {
                case SurfaceMapping.LeafCards:
                case SurfaceMapping.FlutteringLeafCards:
                    return SurfaceTextures.LoadCutout(look.TextureSet, LeafAlphaCutoff);
                default:
                    return SurfaceTextures.Load(look.TextureSet);
            }
        }

        private Material LoadOrCreateMaterial(string name, HouseMaterialLook look)
        {
            string path = $"{MaterialRoot}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = HdrpMaterials.CreateLit(look.Color);
                AssetDatabase.CreateAsset(material, path);
            }

            HdrpMaterials.MakePlain(material);
            HdrpMaterials.SetLitColor(material, look.Color);
            HdrpMaterials.SetSmoothness(material, look.Smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private void EnsureFolder()
        {
            EnsureWorldFolder(_name);
            if (_materialFolder != null)
            {
                EnsureWorldFolder(_materialFolder);
            }
        }

        private static void EnsureWorldFolder(string folder)
        {
            if (!AssetDatabase.IsValidFolder($"{WorldRoot}/{folder}"))
            {
                AssetDatabase.CreateFolder(WorldRoot, folder);
            }
        }

        private InvalidOperationException MissingModel()
        {
            return new InvalidOperationException($"No model at {_modelPath}. Run {_blenderScript} in Blender.");
        }
    }
}
