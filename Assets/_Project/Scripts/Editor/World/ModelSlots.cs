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
            Dictionary<string, HouseMaterialLook> looks = In(modelPath, script).ToDictionary(slot => slot, lookOf);
            new BlenderHouseAssets(materialFolder, script, looks).FromModel(modelPath).ImportMaterials();
            return AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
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

            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Material>().Select(material => material.name).Distinct().ToList();
        }
    }
}
