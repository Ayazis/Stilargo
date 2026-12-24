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

        // CC0, Poly Haven overcast_soil_puresky: even grey, no sun disk. Only its light and reflections matter, so it is small.
        private const string SkyPath = "Assets/_Project/Art/Skies/overcast_soil_puresky/overcast_soil_puresky.hdr";
        private const int SkyFacePixels = 512;

        // The blue hour: that sky's clouds under a painted dusk gradient (Tools/LookContest/make_skies.py).
        private const string DuskSkyPath = "Assets/_Project/Art/Skies/canal_bluehour/canal_bluehour.hdr";

        // Not mirror-smooth: the drawn mirror gives the reflections, this spreads the lamps' glints.
        private const float CanalSmoothness = 0.78f;

        // Measured in the file: the upper half's luminance, weighted by the cosine to straight up and summed over the sky.
        private const float SkyLux = 4.67f;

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
            AssignSky(assets);
            AssignEvening(assets);
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();
            return assets;
        }

        /// <summary>
        /// Imports the overcast sky and gives it to the existing assets, leaving their materials alone (batch:
        /// <c>-executeMethod Stilargo.Editor.Atmosphere.AtmosphereAssetsBuilder.RebuildSky</c>).
        /// </summary>
        [MenuItem("Stilargo/Rebuild Overcast Sky")]
        public static void RebuildSky()
        {
            AtmosphereAssets assets = AssetDatabase.LoadAssetAtPath<AtmosphereAssets>(AssetPath);
            if (assets == null)
            {
                throw new InvalidOperationException($"{AssetPath} is missing. Run Stilargo → Build Atmosphere Assets.");
            }

            AssignSky(assets);
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();
            Debug.Log($"Rebuilt overcast sky, complete: {assets.IsComplete}");
        }

        /// <summary>
        /// Gives the existing assets the dusk sky and the mirroring canal, leaving their other materials alone (batch:
        /// <c>-executeMethod Stilargo.Editor.Atmosphere.AtmosphereAssetsBuilder.RebuildEvening</c>).
        /// </summary>
        [MenuItem("Stilargo/Rebuild Evening Assets")]
        public static void RebuildEvening()
        {
            AtmosphereAssets assets = AssetDatabase.LoadAssetAtPath<AtmosphereAssets>(AssetPath);
            if (assets == null)
            {
                throw new InvalidOperationException($"{AssetPath} is missing. Run Stilargo → Build Atmosphere Assets.");
            }

            AssignEvening(assets);
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();
            Debug.Log($"Rebuilt evening assets, complete: {assets.IsComplete}");
        }

        private static void AssignEvening(AtmosphereAssets assets)
        {
            Material water = HdrpMaterials.CreateLit(Color.black);
            HdrpMaterials.SetSmoothness(water, CanalSmoothness);
            HdrpMaterials.StopScreenSpaceReflections(water);
            HdrpMaterials.MakeWeathered(water, SurfaceWear.Water);
            assets.AssignEvening(LoadSky(DuskSkyPath, "Run Tools/LookContest/make_skies.py."), Save(water, "CanalMirror"));
        }

        private static void AssignSky(AtmosphereAssets assets)
        {
            Cubemap sky = LoadSky(SkyPath, "Download it from https://polyhaven.com/a/overcast_soil_puresky.");
            assets.OvercastSky.Assign(sky, SkyLux);
        }

        private static Cubemap LoadSky(string path, string howToGetIt)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"{path} is missing. {howToGetIt}");
            }

            if (importer.textureShape != TextureImporterShape.TextureCube || importer.maxTextureSize != SkyFacePixels)
            {
                importer.textureShape = TextureImporterShape.TextureCube;
                importer.maxTextureSize = SkyFacePixels;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Cubemap>(path);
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
