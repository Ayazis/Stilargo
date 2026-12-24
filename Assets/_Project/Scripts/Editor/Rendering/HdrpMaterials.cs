using System;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// Creates materials for HDRP, so every builder makes them the same way.
    /// HDRP derives keywords and passes from its properties; ValidateMaterial applies them like the inspector does.
    /// </summary>
    public static class HdrpMaterials
    {
        public const string LitShaderName = "HDRP/Lit";
        public const string UnlitShaderName = "HDRP/Unlit";
        public const string UnlitColorMapProperty = "_UnlitColorMap";
        public const string FogOfWarShaderName = "Stilargo/FogOfWar";

        public const string LeafFlutterShaderName = "Stilargo/HDRP/LeafFlutter";

        public const string WeatheredShaderName = "Stilargo/HDRP/Weathered";
        public const string WeatheredGroundShaderName = "Stilargo/HDRP/WeatheredGround";

        private const string WearKeywordPrefix = "_WEAR_";
        private const string ReceivesSsrProperty = "_ReceivesSSR";
        private const string MotionVectorsPass = "MotionVectors";
        private const string LitColorProperty = "_BaseColor";
        private const string UnlitColorProperty = "_UnlitColor";
        private const string SmoothnessProperty = "_Smoothness";
        private const string BaseColorMapProperty = "_BaseColorMap";
        private const string NormalMapProperty = "_NormalMap";
        private const string MaskMapProperty = "_MaskMap";
        private const string UvBaseProperty = "_UVBase";
        private const string TexWorldScaleProperty = "_TexWorldScale";
        private const string MappingSpaceProperty = "_ObjectSpaceUVMapping";
        private const float MappingInWorldSpace = 0f;
        private const float MappingInObjectSpace = 1f;
        private const float UvBaseUv0 = 0f;
        private const float UvBasePlanar = 4f;
        private const float UvBaseTriplanar = 5f;
        private const string LayeredLitShaderName = "HDRP/LayeredLit";
        private const string LayerCountProperty = "_LayerCount";
        private const int MinLayers = 2;
        private const int MaxLayers = 4;
        private const string HeightMapProperty = "_HeightMap";
        private const string HeightParametrizationProperty = "_HeightMapParametrization";
        private const string ParallaxAmplitudeProperty = "_HeightPoMAmplitude";
        private const string DisplacementModeProperty = "_DisplacementMode";
        private const string ParallaxMaxSamplesProperty = "_PPDMaxSamples";
        private const float HeightAsAmplitude = 1f;
        private const float DisplacementPixel = 2f;
        private const float ParallaxMaxSamples = 32f;
        private const string DoubleSidedProperty = "_DoubleSidedEnable";
        private const string DoubleSidedNormalModeProperty = "_DoubleSidedNormalMode";
        private const float DoubleSidedNormalFlip = 0f;
        private const float DoubleSidedNormalNone = 2f;
        private const string ThicknessProperty = "_Thickness";
        private const string SurfaceTypeProperty = "_SurfaceType";
        private const float SurfaceTransparent = 1f;
        private const string BlendModeProperty = "_BlendMode";
        private const float BlendAlpha = 0f;
        private const string PreserveSpecularProperty = "_EnableBlendModePreserveSpecularLighting";

        // Leaves are thin: light passes through them (0 = fully transmissive, 1 = none).
        private const float LeafThickness = 0.25f;

        // Registered in the default volume profile's diffusion profile list, so materials may use it.
        private const string FoliageDiffusionProfilePath =
            "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/FoliageDiffusionProfile.asset";
        private const string SmoothnessRemapMaxProperty = "_SmoothnessRemapMax";
        private const string DetailMapProperty = "_DetailMap";
        private const string DetailAlbedoScaleProperty = "_DetailAlbedoScale";
        private const string DetailNormalScaleProperty = "_DetailNormalScale";
        private const string DetailSmoothnessScaleProperty = "_DetailSmoothnessScale";

        // Placeholder surfaces read as painted concrete/plastic rather than mirror-smooth.
        private const float PlaceholderSmoothness = 0.35f;

        public static Material CreateLit(Color color)
        {
            var material = new Material(RequireShader(LitShaderName));
            ApplyLit(material, color);
            return material;
        }

        /// <summary>
        /// Ground of two to four scans laid flat over the world, blended by a mask: the first layer lies at the bottom,
        /// red, green and blue bring in the next ones, each over those before it. For the town's ground only.
        /// </summary>
        public static Material CreateLayeredGround(SurfaceLayer[] layers)
        {
            if (layers == null || layers.Length < MinLayers || layers.Length > MaxLayers)
            {
                throw new ArgumentException($"A layered material needs {MinLayers} to {MaxLayers} layers.", nameof(layers));
            }

            var material = new Material(RequireShader(LayeredLitShaderName));
            material.SetFloat(LayerCountProperty, layers.Length);
            for (int index = 0; index < layers.Length; index++)
            {
                ApplyLayer(material, layers[index], index);
            }

            HDMaterial.ValidateMaterial(material);
            return material;
        }

        private static void ApplyLayer(Material material, SurfaceLayer layer, int index)
        {
            SurfaceTextures textures = SurfaceTextures.Load(layer.TextureSet);
            material.SetColor(LitColorProperty + index, layer.Tint);
            material.SetTexture(BaseColorMapProperty + index, textures.Albedo);
            material.SetTexture(NormalMapProperty + index, textures.Normal);
            material.SetTexture(MaskMapProperty + index, textures.Mask);
            material.SetFloat(SmoothnessRemapMaxProperty + index, layer.MaxSmoothness);
            material.SetFloat(UvBaseProperty + index, UvBasePlanar);
            material.SetFloat(TexWorldScaleProperty + index, 1f / layer.MetresPerTile);
        }

        public const string DecalShaderName = "HDRP/Decal";

        /// <summary>
        /// A decal tinting albedo by <paramref name="map"/>'s colour and alpha. With <paramref name="wetSmoothness"/>
        /// above zero it also makes the surface that smooth (puddles); otherwise smoothness is left alone.
        /// </summary>
        public static Material CreateDecal(Texture2D map, float wetSmoothness)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            var material = new Material(RequireShader(DecalShaderName));
            material.SetTexture(BaseColorMapProperty, map);
            material.SetColor(LitColorProperty, Color.white);
            material.SetFloat("_AffectAlbedo", 1f);
            material.SetFloat("_AffectNormal", 0f);
            material.SetFloat("_AffectMetal", 0f);
            material.SetFloat("_AffectSmoothness", wetSmoothness > 0f ? 1f : 0f);
            material.SetFloat(SmoothnessProperty, wetSmoothness);
            // The shine follows the picture's alpha; taken from the mask map, which decals here lack, it fills the whole square.
            material.SetFloat("_MaskBlendSrc", 0f);
            HDMaterial.ValidateMaterial(material);
            return material;
        }

        /// <summary>
        /// Scales a decal's whole opacity (HDRP's Global Opacity, 0.5 by default) on top of its texture's alpha.
        /// </summary>
        public static void SetDecalOpacity(Material decal, float opacity)
        {
            if (decal == null)
            {
                throw new ArgumentNullException(nameof(decal));
            }

            decal.SetFloat("_DecalBlend", Mathf.Clamp01(opacity));
        }

        /// <summary>Soft camera-facing particles (smoke, dust): unlit, alpha-blended, coloured by the texture.</summary>
        public static Material CreateParticle(Texture2D map)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            var material = new Material(RequireShader(UnlitShaderName));
            ApplyUnlit(material, Color.white);
            material.SetTexture(UnlitColorMapProperty, map);
            HDMaterial.SetSurfaceType(material, true);
            material.SetFloat("_DoubleSidedEnable", 1f);
            HDMaterial.ValidateMaterial(material);
            return material;
        }

        public static Material CreateUnlit(Color color)
        {
            var material = new Material(RequireShader(UnlitShaderName));
            ApplyUnlit(material, color);
            return material;
        }

        /// <summary>The full-screen fog of war material; <c>FogOverlay</c> assigns its fog map at runtime.</summary>
        public static Material CreateFogOfWarScreen()
        {
            return new Material(RequireShader(FogOfWarShaderName));
        }

        public static void SetLitColor(Material material, Color color)
        {
            material.SetColor(LitColorProperty, color);
        }

        /// <summary>Makes the surface shine by itself, in nits per colour channel (linear).</summary>
        public static void SetEmission(Material material, Color nits)
        {
            HDMaterial.SetUseEmissiveIntensity(material, false);
            HDMaterial.SetEmissiveColor(material, nits);
            HDMaterial.ValidateMaterial(material);
        }

        public static void SetSmoothness(Material material, float smoothness)
        {
            material.SetFloat(SmoothnessProperty, smoothness);
            HDMaterial.ValidateMaterial(material);
        }

        /// <summary>
        /// Scales the smoothness of the mask map so its shiniest spot gets <paramref name="smoothness"/>, for scans that
        /// mirror the sky too much.
        /// </summary>
        public static void LimitSmoothness(Material material, float smoothness)
        {
            if (!(smoothness >= 0f && smoothness <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(smoothness), smoothness, "Smoothness must lie between 0 and 1.");
            }

            material.SetFloat(SmoothnessRemapMaxProperty, smoothness);
            HDMaterial.ValidateMaterial(material);
        }

        /// <summary>Projects the textures in world space, for scaled boxes whose own UVs would stretch.</summary>
        public static void ApplyTriplanarTextures(Material material, SurfaceTextures textures, float metresPerTile)
        {
            ApplyTextures(material, textures, metresPerTile);
            material.SetFloat(UvBaseProperty, UvBaseTriplanar);
            material.SetFloat(MappingSpaceProperty, MappingInWorldSpace);
            material.SetFloat(TexWorldScaleProperty, 1f / metresPerTile);
            material.SetTextureScale(BaseColorMapProperty, Vector2.one);
            HDMaterial.ValidateMaterial(material);
        }

        /// <summary>
        /// Projects the textures in the model's own space, for models without UVs that move: a world projection would
        /// slide over them.
        /// </summary>
        public static void ApplyObjectTriplanarTextures(Material material, SurfaceTextures textures, float metresPerTile)
        {
            ApplyTextures(material, textures, metresPerTile);
            material.SetFloat(UvBaseProperty, UvBaseTriplanar);
            material.SetFloat(MappingSpaceProperty, MappingInObjectSpace);
            // HDRP leaves its world scale out in object space, so the texture scale sets the tile size.
            material.SetTextureScale(BaseColorMapProperty, Vector2.one / metresPerTile);
            HDMaterial.ValidateMaterial(material);
        }

        /// <summary>Maps the textures through the mesh's UVs, which must be in metres.</summary>
        public static void ApplyMetricUvTextures(Material material, SurfaceTextures textures, float metresPerTile)
        {
            ApplyTextures(material, textures, metresPerTile);
            material.SetFloat(UvBaseProperty, UvBaseUv0);
            material.SetTextureScale(BaseColorMapProperty, Vector2.one / metresPerTile);
            HDMaterial.ValidateMaterial(material);
        }

        /// <summary>
        /// Adds parallax occlusion mapping from a height map, so deep relief such as roof tiles has real depth.
        /// It needs UV mapping, not triplanar.
        /// </summary>
        public static void ApplyParallax(Material material, Texture2D height, float depthCentimetres)
        {
            if (height == null)
            {
                throw new ArgumentNullException(nameof(height));
            }

            material.SetTexture(HeightMapProperty, height);
            material.SetFloat(HeightParametrizationProperty, HeightAsAmplitude);
            material.SetFloat(ParallaxAmplitudeProperty, depthCentimetres);
            material.SetFloat(DisplacementModeProperty, DisplacementPixel);
            material.SetFloat(ParallaxMaxSamplesProperty, ParallaxMaxSamples);
            HDMaterial.ValidateMaterial(material);
        }

        /// <summary>
        /// Lays a detail map (such as large-scale grime) over the base textures, through the same mapping; tiling is
        /// relative to the base texture's tile. Null removes it.
        /// </summary>
        public static void SetDetail(Material material, Texture2D detail, float tilingRelativeToBase)
        {
            if (tilingRelativeToBase <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(tilingRelativeToBase), tilingRelativeToBase, "Tiling must be positive.");
            }

            material.SetTexture(DetailMapProperty, detail);
            material.SetTextureScale(DetailMapProperty, Vector2.one * tilingRelativeToBase);
            material.SetFloat(DetailAlbedoScaleProperty, 1f);
            material.SetFloat(DetailNormalScaleProperty, 0f);
            material.SetFloat(DetailSmoothnessScaleProperty, 1f);
            HDMaterial.ValidateMaterial(material);
        }

        /// <summary>
        /// See-through surfaces such as window glass: alpha-blended at <paramref name="opacity"/>, with reflections kept
        /// at full strength so the pane still mirrors the sky where you can see into the room.
        /// </summary>
        public static void MakeTransparent(Material material, float opacity)
        {
            if (!(opacity > 0f && opacity < 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(opacity), opacity, "Opacity must lie between 0 and 1.");
            }

            material.SetFloat(SurfaceTypeProperty, SurfaceTransparent);
            material.SetFloat(BlendModeProperty, BlendAlpha);
            material.SetFloat(PreserveSpecularProperty, 1f);
            Color color = material.GetColor(LitColorProperty);
            color.a = opacity;
            material.SetColor(LitColorProperty, color);
            HDMaterial.ValidateMaterial(material);
        }

        /// <summary>Renders both faces, with the normal flipped on the back, for single-sheet geometry such as leaves.</summary>
        public static void MakeDoubleSided(Material material)
        {
            material.SetFloat(DoubleSidedProperty, 1f);
            material.SetFloat(DoubleSidedNormalModeProperty, DoubleSidedNormalFlip);
            HDMaterial.ValidateMaterial(material);
        }

        /// <summary>
        /// Leaf cards: alpha-clipped at <paramref name="alphaCutoff"/>, both faces drawn with the mesh's own normals (the
        /// cards carry normals bent outward from the crown, which shade it as one volume), and translucent through
        /// HDRP's foliage diffusion profile, so sunlit leaves glow from behind.
        /// </summary>
        public static void MakeFoliageCards(Material material, float alphaCutoff)
        {
            if (alphaCutoff <= 0f || alphaCutoff >= 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(alphaCutoff), alphaCutoff, "Cutoff must lie between 0 and 1.");
            }

            HDMaterial.SetAlphaClipping(material, true);
            HDMaterial.SetAlphaCutoff(material, alphaCutoff);
            material.SetFloat(DoubleSidedProperty, 1f);
            material.SetFloat(DoubleSidedNormalModeProperty, DoubleSidedNormalNone);
            material.SetMaterialType(MaterialId.LitTranslucent);
            HDMaterial.SetDiffusionProfile(material, RequireFoliageProfile());
            material.SetFloat(ThicknessProperty, LeafThickness);
            HDMaterial.ValidateMaterial(material);
        }

        /// <summary>
        /// Swaps a finished leaf-card material to <see cref="LeafFlutterShaderName"/>, HDRP/Lit with leaves that move in the
        /// wind. Do this last: HDRP only validates materials on its own shaders, and the settings carry over.
        /// </summary>
        public static void MakeFluttering(Material leafCards)
        {
            SwapShader(leafCards, LeafFlutterShaderName);
            leafCards.SetShaderPassEnabled(MotionVectorsPass, true);
        }

        /// <summary>
        /// Swaps a finished opaque material to <see cref="WeatheredShaderName"/>, HDRP/Lit with wear painted by world
        /// position. Do this last, like <see cref="MakeFluttering"/>.
        /// </summary>
        public static void MakeWeathered(Material material, SurfaceWear wear)
        {
            if (wear == SurfaceWear.None)
            {
                return;
            }

            SwapShader(material, WeatheredShaderName);
            material.EnableKeyword(WearKeywordPrefix + wear.ToString().ToUpperInvariant());
        }

        /// <summary>
        /// Swaps the town's layered ground to HDRP/LayeredLit with puddles by world position. Do this last, like
        /// <see cref="MakeWeathered"/>.
        /// </summary>
        public static void MakeWeatheredGround(Material layered)
        {
            SwapShader(layered, WeatheredGroundShaderName);
        }

        /// <summary>Puts a weathered or fluttering material back on HDRP/Lit, so it can be changed and validated again.</summary>
        public static void MakePlain(Material material)
        {
            foreach (string wear in Enum.GetNames(typeof(SurfaceWear)))
            {
                material.DisableKeyword(WearKeywordPrefix + wear.ToUpperInvariant());
            }

            SwapShader(material, LitShaderName);
        }

        /// <summary>Leaves the reflections to probes, for flat mirrors such as water that a planar probe serves better.</summary>
        public static void StopScreenSpaceReflections(Material material)
        {
            material.SetFloat(ReceivesSsrProperty, 0f);
            HDMaterial.ValidateMaterial(material);
        }

        /// <summary>Puts a fluttering material back on HDRP/Lit, so its settings can be changed and validated again.</summary>
        public static void MakeStill(Material leafCards)
        {
            SwapShader(leafCards, LitShaderName);
        }

        // Unity may reset the render queue to the new shader's own.
        private static void SwapShader(Material material, string shaderName)
        {
            int renderQueue = material.renderQueue;
            material.shader = RequireShader(shaderName);
            material.renderQueue = renderQueue;
        }

        private static DiffusionProfileSettings RequireFoliageProfile()
        {
            var profile = UnityEditor.AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>(FoliageDiffusionProfilePath);
            if (profile == null)
            {
                throw new InvalidOperationException($"HDRP's foliage diffusion profile is missing at {FoliageDiffusionProfilePath}.");
            }

            return profile;
        }

        /// <summary>Maps the textures through the mesh's own UVs, once, as authored characters expect.</summary>
        public static void ApplyUvTextures(Material material, SurfaceTextures textures)
        {
            ApplyTextures(material, textures, 1f);
            material.SetFloat(UvBaseProperty, UvBaseUv0);
            HDMaterial.ValidateMaterial(material);
        }

        private static void ApplyTextures(Material material, SurfaceTextures textures, float metresPerTile)
        {
            if (metresPerTile <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(metresPerTile), metresPerTile, "Tile size must be positive.");
            }

            material.SetTexture(BaseColorMapProperty, textures.Albedo);
            material.SetTexture(NormalMapProperty, textures.Normal);
            material.SetTexture(MaskMapProperty, textures.Mask);
        }

        private static void ApplyLit(Material material, Color color)
        {
            SetLitColor(material, color);
            material.SetFloat("_Smoothness", PlaceholderSmoothness);
            HDMaterial.ValidateMaterial(material);
        }

        private static void ApplyUnlit(Material material, Color color)
        {
            material.SetColor(UnlitColorProperty, color);
            HDMaterial.ValidateMaterial(material);
        }

        private static Shader RequireShader(string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new InvalidOperationException($"Shader '{shaderName}' not found. Is HDRP installed?");
            }

            return shader;
        }
    }
}
