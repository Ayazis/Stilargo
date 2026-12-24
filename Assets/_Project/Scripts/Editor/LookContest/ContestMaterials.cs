using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Rendering;
using Stilargo.Editor.Rendering;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.LookContest
{
    /// <summary>
    /// Contest-only copies of the materials, by the names the models use, so the game's own materials stay as they are.
    /// Textures are the game's; tints, tile sizes and wear come from the web version (<see cref="ContestSurface"/>).
    /// </summary>
    internal sealed class ContestMaterials
    {
        private const string Textures = "Assets/_Project/Art/Textures/";
        private const string ScannedModels = "Assets/_Project/Art/Models/Scanned/";
        private const string SoldierTextures = "Assets/_Project/Art/Models/Units/Military_Male_01/Textures/";
        private const string GameLeaves = "Assets/_Project/World/CanalTownMaterials/LeafCard.mat";
        private const string SoldierPrefix = "Soldier:";
        private const string BakedSuffix = "Baked";
        private const float LeafCutoff = 0.41f;

        // Light through HDRP's leaves adds to what the web version's tint already allows for.
        private static readonly Color LeafTone = new Color(0.8f, 0.84f, 0.46f);
        private const string IvySheet = "ivy_cards";
        private static readonly Color IvyTone = new Color(0.5f, 0.78f, 0.3f);
        private const float LeafMaxSmoothness = 0.25f;
        private const float DullSmoothness = 0.15f;

        // Not mirror-smooth: the drawn mirror gives the reflections, this spreads the lamps' glints.
        private const float WaterSmoothness = 0.78f;
        private const float GlassSmoothness = 0.83f;
        private static readonly LinearColor WaterColour = CanalMirrorSettings.DefaultColor;

        private readonly Dictionary<string, ContestSurface> _surfaces;
        private readonly Dictionary<string, Material> _made = new Dictionary<string, Material>();
        private readonly SortedSet<string> _kept = new SortedSet<string>();

        public ContestMaterials(IEnumerable<ContestSurface> surfaces)
        {
            _surfaces = surfaces.ToDictionary(surface => surface.name);
        }

        /// <summary>Names without a contest version; those models keep the game's material.</summary>
        public IEnumerable<string> Kept => _kept;

        /// <param name="original">The game's material, kept when the web version has nothing special for the name.</param>
        public Material For(string name, Material original)
        {
            if (!_made.TryGetValue(name, out Material material))
            {
                material = Create(name);
                if (material == null)
                {
                    _kept.Add(name);
                    material = original != null ? original : HdrpMaterials.CreateLit(Color.grey);
                }

                _made.Add(name, material);
            }

            return material;
        }

        public Material Water()
        {
            Material material = HdrpMaterials.CreateLit(new Color(WaterColour.R, WaterColour.G, WaterColour.B).gamma);
            HdrpMaterials.SetSmoothness(material, WaterSmoothness);
            HdrpMaterials.StopScreenSpaceReflections(material);
            HdrpMaterials.MakeWeathered(material, SurfaceWear.Water);
            return material;
        }

        private Material Create(string name)
        {
            if (_surfaces.TryGetValue(name, out ContestSurface surface))
            {
                return FromSurface(surface);
            }

            if (name.StartsWith(SoldierPrefix, StringComparison.Ordinal))
            {
                return Soldier(name.Substring(SoldierPrefix.Length));
            }

            if (name.EndsWith(BakedSuffix, StringComparison.Ordinal))
            {
                return UvMapped(Textures + name + "/", name, ".jpg", Color.white, SurfaceWear.Foot);
            }

            switch (name)
            {
                case "Glass": return Glass();
                case "LampGlow": return Plain("#9a8f74", 0.15f, 0f);
                case "Grass": return Grass();
                case "Wire": return Plain("#2a2923", 0.3f, 0f);
                case "MossClump": return Plain("#555932", 0.03f, 0f);
                case "LitterPlaster": return Plain("#997e62", 0.09f, 0f);
                case "BrickBroken": return Plain("#964f37", 0.04f, 0f);
                case "RoofUnder": return Plain("#422a1b", DullSmoothness, 0f);
                case "Bronze": return Plain("#9a6f42", 0.48f, 0.8f);
                default: return null;
            }
        }

        private static Material FromSurface(ContestSurface surface)
        {
            Color tint = ContestSpace.Colour(surface.tint);
            string folder = Textures + surface.sheet + "/";
            switch (surface.kind)
            {
                case "Card":
                    return Card(folder, surface.sheet, tint);
                case "Prop":
                    return UvMapped(ScannedModels + surface.sheet + "/", surface.sheet, ".png", tint, SurfaceWear.None);
                case "Scan" when surface.metres <= 0f:
                    return UvMapped(folder, surface.sheet, ".jpg", tint, SurfaceWear.None);
                case "Scan":
                    Material material = HdrpMaterials.CreateLit(tint);
                    HdrpMaterials.ApplyTriplanarTextures(material, SurfaceTextures.LoadAsImported(folder, surface.sheet, ".jpg"), surface.metres);
                    HdrpMaterials.MakeWeathered(material, WearOf(surface));
                    return material;
                default:
                    throw new InvalidOperationException($"Unknown surface kind '{surface.kind}' for {surface.name}.");
            }
        }

        private static SurfaceWear WearOf(ContestSurface surface)
        {
            return string.IsNullOrEmpty(surface.wear) ? SurfaceWear.None : Enum.Parse<SurfaceWear>(surface.wear);
        }

        private static Material UvMapped(string folder, string sheet, string extension, Color tint, SurfaceWear wear)
        {
            Material material = HdrpMaterials.CreateLit(tint);
            HdrpMaterials.ApplyUvTextures(material, SurfaceTextures.LoadAsImported(folder, sheet, extension));
            HdrpMaterials.MakeWeathered(material, wear);
            return material;
        }

        // A copy of the game's leaves: HDRP stores their light-through-leaf profile only with saved materials.
        private static Material Card(string folder, string sheet, Color tint)
        {
            var leaves = AssetDatabase.LoadAssetAtPath<Material>(GameLeaves);
            if (leaves == null)
            {
                throw new InvalidOperationException($"No leaf material at {GameLeaves}. Run Stilargo → Rebuild Trees.");
            }

            var material = new Material(leaves) { name = sheet };
            SurfaceTextures textures = SurfaceTextures.LoadAsImported(folder, sheet, ".png");
            material.SetTexture("_BaseColorMap", textures.Albedo);
            material.SetTexture("_NormalMap", textures.Normal);
            material.SetTexture("_MaskMap", textures.Mask);
            material.SetColor("_BaseColor", tint * (sheet == IvySheet ? IvyTone : LeafTone));
            material.SetFloat("_SmoothnessRemapMax", LeafMaxSmoothness);
            material.SetFloat("_AlphaCutoff", LeafCutoff);
            return material;
        }

        private static Material Soldier(string part)
        {
            Material material = HdrpMaterials.CreateLit(Color.white);
            HdrpMaterials.SetSmoothness(material, 0.28f);
            HdrpMaterials.ApplyUvTextures(material, SurfaceTextures.LoadAsImported(SoldierTextures, part, ".png"));
            return material;
        }

        private static Material Glass()
        {
            Material material = Plain("#0c1013", GlassSmoothness, 0f);
            HdrpMaterials.MakeWeathered(material, SurfaceWear.Window);
            return material;
        }

        private static Material Grass()
        {
            Material material = Plain("#ffffff", 0.05f, 0f);
            HdrpMaterials.MakeDoubleSided(material);
            HdrpMaterials.MakeWeathered(material, SurfaceWear.Grass);
            return material;
        }

        private static Material Plain(string colour, float smoothness, float metallic)
        {
            Material material = HdrpMaterials.CreateLit(ContestSpace.Colour(colour));
            material.SetFloat("_Metallic", metallic);
            HdrpMaterials.SetSmoothness(material, smoothness);
            return material;
        }
    }
}
