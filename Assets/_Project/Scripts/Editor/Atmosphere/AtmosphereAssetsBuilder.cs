using System;
using Stilargo.Editor.Rendering;
using Stilargo.Gameplay.Rendering;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.Atmosphere
{
    /// <summary>
    /// Builds <see cref="AtmosphereAssets"/>: decal and particle materials from the procedural textures under
    /// <c>Art/Textures/atmosphere</c> (<c>Tools/Art/make_atmosphere_textures.py</c>) and the distant hills' grass.
    /// Rebuilding replaces the materials; swap any of them for authored ones in the asset's inspector.
    /// </summary>
    public static class AtmosphereAssetsBuilder
    {
        public const string AssetPath = "Assets/_Project/Settings/AtmosphereAssets.asset";

        private const string TextureFolder = "Assets/_Project/Art/Textures/atmosphere";
        private const string MaterialFolder = "Assets/_Project/Art/Materials/Atmosphere";
        private const float PuddleSmoothness = 0.92f;
        private const float DrySurface = 0f;
        private const float FullOpacity = 1f;
        private const string HillTextures = "Grass004";
        private const float HillMetresPerTile = 30f;
        private static readonly Color HillTint = new Color(0.72f, 0.74f, 0.6f);

        [MenuItem("Stilargo/Build Atmosphere Assets")]
        public static AtmosphereAssets Build()
        {
            EnsureFolder(MaterialFolder);
            AtmosphereAssets assets = AssetDatabase.LoadAssetAtPath<AtmosphereAssets>(AssetPath);
            if (assets == null)
            {
                assets = ScriptableObject.CreateInstance<AtmosphereAssets>();
                AssetDatabase.CreateAsset(assets, AssetPath);
            }

            assets.Assign(
                Save(HdrpMaterials.CreateDecal(LoadDecalTexture("WallGrime"), DrySurface), "WallGrime"),
                Save(HdrpMaterials.CreateDecal(LoadDecalTexture("Puddle"), PuddleSmoothness), "Puddle"),
                Save(HdrpMaterials.CreateDecal(LoadDecalTexture("Stain"), DrySurface), "Stain"),
                Save(HdrpMaterials.CreateDecal(LoadDecalTexture("Moss"), DrySurface), "Moss"));
            assets.AssignBuildingWear(Save(WearDecal("RoofMoss"), "RoofMoss"), Save(WearDecal("WallFoot"), "WallFoot"));
            assets.AssignEffects(
                Save(HdrpMaterials.CreateParticle(LoadDecalTexture("SmokePuff")), "SmokePuff"),
                Save(HdrpMaterials.CreateParticle(LoadDecalTexture("DustPuff")), "DustPuff"),
                Save(HillMaterial(), "DistantHills"));
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();
            return assets;
        }

        /// <summary>The asset if it exists, built otherwise.</summary>
        public static AtmosphereAssets LoadOrBuild()
        {
            AtmosphereAssets assets = AssetDatabase.LoadAssetAtPath<AtmosphereAssets>(AssetPath);
            return assets != null && assets.IsComplete ? assets : Build();
        }

        // Wear decals carry their strength in the texture's alpha, so they draw at full global opacity.
        private static Material WearDecal(string textureName)
        {
            Material material = HdrpMaterials.CreateDecal(LoadDecalTexture(textureName), DrySurface);
            HdrpMaterials.SetDecalOpacity(material, FullOpacity);
            return material;
        }

        private static Material HillMaterial()
        {
            Material material = HdrpMaterials.CreateLit(HillTint);
            HdrpMaterials.ApplyMetricUvTextures(material, SurfaceTextures.Load(HillTextures), HillMetresPerTile);
            return material;
        }

        private static Texture2D LoadDecalTexture(string name)
        {
            string path = $"{TextureFolder}/{name}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"{path} is missing. Run Tools/Art/make_atmosphere_textures.py.");
            }

            if (!importer.alphaIsTransparency || importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material Save(Material material, string name)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(material, path);
                return material;
            }

            existing.shader = material.shader;
            existing.CopyPropertiesFromMaterial(material);
            existing.shaderKeywords = material.shaderKeywords;
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(folder).Replace(System.IO.Path.DirectorySeparatorChar, '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }
    }
}
