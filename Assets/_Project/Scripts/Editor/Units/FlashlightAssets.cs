using System;
using System.IO;
using Stilargo.Editor.Rendering;
using Stilargo.Gameplay.Flashlights;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.Units
{
    /// <summary>
    /// Builds the flashlight prefab from the model made by <c>Tools/Art/build_flashlight.py</c>. It goes into a Resources
    /// folder, where <see cref="FlashlightModels"/> loads it, because no scene references it.
    /// </summary>
    public static class FlashlightAssets
    {
        private const string ModelFolder = "Assets/_Project/Art/Models/Flashlight";
        private const string ModelPath = ModelFolder + "/Flashlight.fbx";
        private const string MaterialFolder = ModelFolder + "/Materials";
        private const string PrefabFolder = "Assets/_Project/Units/Resources";
        private const string PrefabPath = PrefabFolder + "/" + FlashlightModels.ResourcePath + ".prefab";
        private const string BodyMaterialName = "Flashlight";

        // The mask map carries the smoothness, so this only scales it.
        private const float BodySmoothness = 1f;
        private const float LensSmoothness = 0.9f;

        private static readonly Color LensColor = new Color(0.8f, 0.78f, 0.7f);

        // Only what shows in the editor: in the game the evening's config sets the brightness of the glass.
        private static readonly Color LensEmission = new Color(1f, 0.78f, 0.5f) * 60000f;

        /// <summary>Rebuilds the materials and the prefab; safe to run again, and the way to pick up a changed model.</summary>
        [MenuItem("Stilargo/Build Flashlight Prefab")]
        public static void Build()
        {
            GameObject model = ImportModel();
            Directory.CreateDirectory(PrefabFolder);
            var root = new GameObject(FlashlightModels.ResourcePath);
            try
            {
                // The FBX already points along +Z with its pivot in the grip, so it goes in unturned.
                PrefabUtility.InstantiatePrefab(model, root.transform);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Built {PrefabPath}.");
        }

        private static GameObject ImportModel()
        {
            if (!(AssetImporter.GetAtPath(ModelPath) is ModelImporter importer))
            {
                throw new InvalidOperationException($"No flashlight model at {ModelPath}; run Tools/Art/build_flashlight.py in Blender.");
            }

            Remap(importer, BodyMaterialName, RefreshMaterial(BodyMaterialName, DressBody));
            Remap(importer, FlashlightModel.LensMaterialName, RefreshMaterial(FlashlightModel.LensMaterialName, DressLens));
            importer.animationType = ModelImporterAnimationType.None;
            importer.addCollider = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        }

        private static void Remap(ModelImporter importer, string slot, Material material)
        {
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), slot), material);
        }

        private static void DressBody(Material material)
        {
            HdrpMaterials.SetSmoothness(material, BodySmoothness);
            HdrpMaterials.ApplyUvTextures(material, SurfaceTextures.LoadPng(ModelFolder, BodyMaterialName));
        }

        private static void DressLens(Material material)
        {
            HdrpMaterials.SetLitColor(material, LensColor);
            HdrpMaterials.SetSmoothness(material, LensSmoothness);
            HdrpMaterials.SetEmission(material, LensEmission);
        }

        private static Material RefreshMaterial(string name, Action<Material> dress)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Directory.CreateDirectory(MaterialFolder);
                material = HdrpMaterials.CreateLit(Color.white);
                AssetDatabase.CreateAsset(material, path);
            }

            dress(material);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
