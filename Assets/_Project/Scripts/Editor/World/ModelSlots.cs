using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.World
{
    /// <summary>Imports a Blender-built model with a material for each slot it really has, so no list of slots per model is kept.</summary>
    internal static class ModelSlots
    {
        public static GameObject Import(string modelPath, string script, string materialFolder, Func<string, HouseMaterialLook> lookOf)
        {
            new BlenderHouseAssets(materialFolder, script, LooksOf(modelPath, script, lookOf)).FromModel(modelPath).ImportMaterials();
            return AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        }

        /// <summary>The look of each slot the model really has.</summary>
        public static IReadOnlyDictionary<string, HouseMaterialLook> LooksOf(string modelPath, string script, Func<string, HouseMaterialLook> lookOf)
        {
            return In(modelPath, script).ToDictionary(slot => slot, lookOf);
        }

        // Without remaps every slot comes in as a material named after it.
        private static IEnumerable<string> In(string modelPath, string script)
        {
            if (!(AssetImporter.GetAtPath(modelPath) is ModelImporter importer))
            {
                throw new InvalidOperationException($"No model at {modelPath}. Run {script} in Blender.");
            }

            foreach (AssetImporter.SourceAssetIdentifier remap in importer.GetExternalObjectMap().Keys.Where(key => key.type == typeof(Material)).ToList())
            {
                importer.RemoveRemap(remap);
            }

            // None of these models is animated; with a rig each copy in the town would carry an Animator.
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Material>().Select(material => material.name).Distinct().ToList();
        }
    }
}
