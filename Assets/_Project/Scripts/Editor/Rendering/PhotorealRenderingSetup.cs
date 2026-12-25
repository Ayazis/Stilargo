using System;
using Stilargo.Core.Rendering;
using Stilargo.Gameplay.Rendering;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// Makes HDRP the project's pipeline and applies the settings our photoreal target needs: linear color,
    /// physical light units, high-quality shadows, screen-space effects, and a global volume with a
    /// physically based sky with sparse volumetric clouds, automatic exposure, horizon depth of field,
    /// a light golden-hour haze and a warm-highlight / cool-shadow grade, plus HDRP's water system for the canal and pond.
    /// Safe to rerun. Batch: -executeMethod Stilargo.Editor.Rendering.PhotorealRenderingSetup.Apply
    /// </summary>
    public static class PhotorealRenderingSetup
    {
        private const string SettingsFolder = "Assets/_Project/Settings";
        private const string PipelinePath = SettingsFolder + "/HdrpPipeline.asset";
        private const int FullResolutionMipLimit = 0;

        private const float BloomIntensity = 0f;
        private const float VignetteIntensity = 0.2f;
        private const float NoMotionBlur = 0f;

        // Shadows: the RTS camera sees far, so cascades reach the whole city at a sharp resolution.
        private const int DirectionalShadowResolutionLow = 1024;
        private const int DirectionalShadowResolutionMedium = 2048;
        private const int DirectionalShadowResolutionHigh = 4096;
        private const float MaxShadowDistanceMeters = 600f;
        private const int ShadowCascadeCount = 4;

        // Ambient occlusion at building scale: a wide radius gives wall bases and street corners a soft gradient,
        // a moderate intensity keeps sky-lit shadow sides readable, and the golden sun itself is never occluded. Medium
        // traces at half resolution: that wide radius fills the screen when zoomed into a room, where High took 2-3 ms at 4K.
        private const float AmbientOcclusionIntensity = 0.6f;
        private const float AmbientOcclusionRadiusMeters = 2.5f;
        private const float AmbientOcclusionDirectLightingStrength = 0f;

        // Nothing can be baked in a city generated at runtime, so the sky's ambient probe is the only indirect
        // diffuse light. It misses the light bounced around sunlit streets, so a mild boost stands in for it.
        private const float IndirectDiffuseLightingMultiplier = 1.25f;

        // SSGI stays off: from the high RTS camera most bounce sources (sunlit facades facing away from the camera)
        // are not on screen, so it adds little for 2-4 ms at 4K, and at Medium it flickered and crushed alleys to black.
        // MatchLighting switches it on per match. It then uses the stable High tier (128 ray steps, two denoiser passes)
        // at half resolution: at full resolution it took 20-36 ms of a 4K frame on an RTX 4070, more than everything
        // else together, and bounced light is too soft for the difference to show.
        private const bool IsScreenSpaceGlobalIlluminationEnabled = false;
        private const bool IsScreenSpaceGlobalIlluminationFullResolution = false;

        // Grading: Neutral tonemapping keeps the warm oranges natural and does not crush the shadows the way the
        // ACES toe does, so contrast and saturation are added back in the grade. Split toning pushes highlights
        // gently warm and shadows toward sky blue; neutral grey (0.5) is no tint. White balance stays neutral so
        // the warm sun reads golden instead of being corrected to white.
        private const float ContrastPercent = ColorGrade.DefaultContrastPercent;
        private const float SaturationPercent = ColorGrade.DefaultSaturationPercent;
        private const float WhiteBalanceTemperature = ColorGrade.DefaultWarmthPercent;

        // Neutral tonemapping already lifts the midtones by about 0.4 EV over ACES, so only a small lift remains.
        // The limits (EV100) cover golden-hour daylight, so exposure neither pumps up in a shaded street nor dims
        // when the low-tilt view fills with bright sky.
        private const float ExposureCompensationEv = 0.2f;
        private const int DecalAtlasSizePixels = 4096;

        // Street wear plus building wear put well over HDRP's default 512 decals in a town view; extra ones are dropped.
        private const int MaxDecalsOnScreen = 2048;
        private const float MinRenderScalePercent = 50f;
        private const float MaxRenderScalePercent = 100f;
        private const string DlssUpscalerName = "DLSS";
        private const string InstancedDrawingShaderField = "m_BrgStripping";
        private const string Fsr2UpscalerName = "FSR2";
        private const float ExposureLimitMinEv100 = 10f;
        private const float ExposureLimitMaxEv100 = 15f;

        // Aerial perspective: a light golden-hour haze. The play area stays clear while distant blocks fade into
        // the sky colour, which gives the city depth and scale.
        private const float FogMeanFreePathMeters = 1000f;
        private const float FogBaseHeightMeters = 0f;
        private const float FogMaximumHeightMeters = 120f;
        private const float FilmGrainIntensity = 0.12f;

        // Contact shadows ground kerbs, props, sills and wall bases where the cascades are too coarse. HDRP's
        // defaults (0.15 m rays, gone beyond 50 m) are tuned for first-person; the RTS camera sits 10-60 m up and
        // tilts down to 25 degrees, so rays are longer (HDRP caps them at 1 m) and they reach the whole play view.
        private const float ContactShadowLengthMeters = 0.6f;
        private const float ContactShadowMaxDistanceMeters = 200f;
        private const float ContactShadowFadeDistanceMeters = 40f;
        private const float ContactShadowOpacity = 0.9f;

        // Only the far horizon softens, so zooming never blurs the play area.

        // Water: HDRP's water system draws the canal and the pond (their look is in Water.json). 128 samples per
        // simulation band keeps the ripples crisp for a few hundredths of a millisecond. Without ray tracing, the water
        // mirrors buildings only through transparent SSR, a screen-space trace over the water pixels; switch it off
        // here if the GPU budget gets tight (the water then mirrors only the sky). It needs the transparent depth prepass.
        private const WaterSimulationResolution WaterBandResolution = WaterSimulationResolution.Medium128;
        private const bool IsWaterScreenSpaceReflectionEnabled = true;

        [MenuItem("Stilargo/Apply Photoreal Rendering Settings")]
        public static void Apply()
        {
            ApplyPlayerAndGraphicsSettings();
            ApplyQualitySettings();
            GraphicsSettings.defaultRenderPipeline = LoadOrCreatePipeline();
            LoadOrCreateVolumeProfile();
            AssetDatabase.SaveAssets();
            Debug.Log("Photoreal HDRP settings applied.");
        }

        private static void ApplyPlayerAndGraphicsSettings()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            GraphicsSettings.lightsUseLinearIntensity = true;
            GraphicsSettings.lightsUseColorTemperature = true;
            KeepInstancedDrawingShaders();
        }

        // The GPU Resident Drawer draws with these variants; without them its objects are missing from a player.
        // Unity has no public setter for this Graphics setting.
        private static void KeepInstancedDrawingShaders()
        {
            var fields = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            SerializedProperty stripping = fields.FindProperty(InstancedDrawingShaderField)
                ?? throw new InvalidOperationException($"The Graphics settings have no field '{InstancedDrawingShaderField}' in this Unity version.");
            stripping.intValue = (int)BatchRendererGroupStrippingMode.KeepAll;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ApplyQualitySettings()
        {
            int originalLevel = QualitySettings.GetQualityLevel();
            for (int level = 0; level < QualitySettings.names.Length; level++)
            {
                QualitySettings.SetQualityLevel(level, false);
                // Levels fall back to the default pipeline; a leftover URP override would win otherwise.
                QualitySettings.renderPipeline = null;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                QualitySettings.globalTextureMipmapLimit = FullResolutionMipLimit;
            }

            QualitySettings.SetQualityLevel(originalLevel, false);
        }

        private static HDRenderPipelineAsset LoadOrCreatePipeline()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            RenderPipelineSettings settings = pipeline.currentPlatformRenderPipelineSettings;
            settings.supportSSAO = true;
            settings.supportSSR = true;
            settings.supportSSGI = true;
            settings.supportVolumetrics = true;
            settings.supportMotionVectors = true;
            settings.supportVolumetricClouds = true;
            ApplyShadowQuality(ref settings);
            ApplyWaterSupport(ref settings);
            ApplyDecalSupport(ref settings);
            ApplyUpscaling(ref settings);
            ApplyInstancedDrawing(ref settings);
            pipeline.currentPlatformRenderPipelineSettings = settings;
            EditorUtility.SetDirty(pipeline);
            return pipeline;
        }

        // Street wear, facade grime and building wear are HDRP decals; a larger atlas keeps them sharp.
        private static void ApplyDecalSupport(ref RenderPipelineSettings settings)
        {
            settings.supportDecals = true;
            settings.decalSettings.atlasWidth = DecalAtlasSizePixels;
            settings.decalSettings.atlasHeight = DecalAtlasSizePixels;
            settings.lightLoopSettings.maxDecalsOnScreen = MaxDecalsOnScreen;
        }

        // The graphics menu's render scale renders smaller and upscales: DLSS on NVIDIA cards, FSR 2 elsewhere. STP is
        // left out: with software dynamic resolution HDRP never runs it. DLSS's own "optimal settings" would ignore
        // the menu's render scale, so they are off.
        private static void ApplyUpscaling(ref RenderPipelineSettings settings)
        {
            GlobalDynamicResolutionSettings dynamicResolution = settings.dynamicResolutionSettings;
            dynamicResolution.enabled = true;
            dynamicResolution.dynResType = DynamicResolutionType.Software;
            dynamicResolution.minPercentage = MinRenderScalePercent;
            dynamicResolution.maxPercentage = MaxRenderScalePercent;
            dynamicResolution.advancedUpscalerNames = new System.Collections.Generic.List<string> { DlssUpscalerName, Fsr2UpscalerName };
            dynamicResolution.DLSSUseOptimalSettings = false;
            dynamicResolution.FSR2UseOptimalSettings = false;
            settings.dynamicResolutionSettings = dynamicResolution;
        }

        // The town repeats a few hundred models thousands of times, and each part was drawn on its own: up to 98,000 draws
        // a frame in a low view. The GPU Resident Drawer draws equal parts together, a quarter of the draws, which takes
        // 1 to 3 ms off the main thread. Objects with a property block stay outside it, so tint with shared materials
        // (TintedMaterials). Its occlusion test stays off: from above little is hidden, and the test itself took 1.1 ms
        // of the graphics card's time (0.4 ms gained in the lowest view).
        private static void ApplyInstancedDrawing(ref RenderPipelineSettings settings)
        {
            settings.gpuResidentDrawerSettings.mode = GPUResidentDrawerMode.InstancedDrawing;
            settings.gpuResidentDrawerSettings.enableOcclusionCullingInCameras = false;
        }

        // One sun shadow map size per level; the graphics menu's shadow quality picks Low, Medium or High.
        private static void ApplyShadowQuality(ref RenderPipelineSettings settings)
        {
            settings.hdShadowInitParams.directionalShadowFilteringQuality = HDShadowFilteringQuality.High;
            settings.hdShadowInitParams.maxDirectionalShadowMapResolution = DirectionalShadowResolutionHigh;
            settings.hdShadowInitParams.shadowResolutionDirectional = new IntScalableSetting(
                new[] { DirectionalShadowResolutionLow, DirectionalShadowResolutionMedium, DirectionalShadowResolutionHigh, DirectionalShadowResolutionHigh },
                ScalableSettingSchemaId.With4Levels);
        }

        private static void ApplyWaterSupport(ref RenderPipelineSettings settings)
        {
            settings.supportWater = true;
            settings.waterSimulationResolution = WaterBandResolution;
            settings.supportSSRTransparent = IsWaterScreenSpaceReflectionEnabled;
            settings.supportTransparentDepthPrepass = true;
        }

        private static void LoadOrCreateVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PhotorealSceneDefaults.VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, PhotorealSceneDefaults.VolumeProfilePath);
            }

            ApplySky(profile);
            ApplyExposure(profile);
            ApplyFog(profile);
            ApplyShadows(profile);
            ApplyIndirectLighting(profile);
            ApplyAmbientOcclusion(profile);
            ApplyGlobalIllumination(profile);
            ApplyScreenSpaceEffects(profile);
            ApplyWater(profile);
            ApplyPostProcessing(profile);
            ApplyGrading(profile);
            EditorUtility.SetDirty(profile);
        }

        private static void ApplySky(VolumeProfile profile)
        {
            VisualEnvironment environment = GetOrAdd<VisualEnvironment>(profile);
            environment.skyType.Override((int)SkyType.PhysicallyBased);
            environment.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            GetOrAdd<PhysicallyBasedSky>(profile);

            VolumetricClouds clouds = GetOrAdd<VolumetricClouds>(profile);
            clouds.enable.Override(true);
            clouds.cloudPreset = VolumetricClouds.CloudPresets.Sparse;
        }

        private static void ApplyShadows(VolumeProfile profile)
        {
            HDShadowSettings shadows = GetOrAdd<HDShadowSettings>(profile);
            shadows.maxShadowDistance.Override(MaxShadowDistanceMeters);
            shadows.cascadeShadowSplitCount.Override(ShadowCascadeCount);
            GetOrAdd<MicroShadowing>(profile).enable.Override(true);
        }

        private static void ApplyExposure(VolumeProfile profile)
        {
            Exposure exposure = GetOrAdd<Exposure>(profile);
            exposure.mode.Override(ExposureMode.AutomaticHistogram);
            exposure.compensation.Override(ExposureCompensationEv);
            exposure.limitMin.Override(ExposureLimitMinEv100);
            exposure.limitMax.Override(ExposureLimitMaxEv100);
        }

        private static void ApplyFog(VolumeProfile profile)
        {
            // Earlier dense fog greyed out the whole city; this one only tints the distance.
            Fog fog = GetOrAdd<Fog>(profile);
            fog.enabled.Override(true);
            fog.colorMode.Override(FogColorMode.SkyColor);
            fog.meanFreePath.Override(FogMeanFreePathMeters);
            fog.baseHeight.Override(FogBaseHeightMeters);
            fog.maximumHeight.Override(FogMaximumHeightMeters);
            fog.enableVolumetricFog.Override(false);
        }

        private static void ApplyIndirectLighting(VolumeProfile profile)
        {
            IndirectLightingController indirectLighting = GetOrAdd<IndirectLightingController>(profile);
            indirectLighting.indirectDiffuseLightingMultiplier.Override(IndirectDiffuseLightingMultiplier);
        }

        private static void ApplyAmbientOcclusion(VolumeProfile profile)
        {
            ScreenSpaceAmbientOcclusion ambientOcclusion = GetOrAdd<ScreenSpaceAmbientOcclusion>(profile);
            ambientOcclusion.intensity.Override(AmbientOcclusionIntensity);
            ambientOcclusion.radius.Override(AmbientOcclusionRadiusMeters);
            ambientOcclusion.directLightingStrength.Override(AmbientOcclusionDirectLightingStrength);
            ambientOcclusion.quality.Override((int)ScalableSettingLevelParameter.Level.Medium);
        }

        private static void ApplyGlobalIllumination(VolumeProfile profile)
        {
            GlobalIllumination globalIllumination = GetOrAdd<GlobalIllumination>(profile);
            globalIllumination.enable.Override(IsScreenSpaceGlobalIlluminationEnabled);
            globalIllumination.quality.Override((int)ScalableSettingLevelParameter.Level.High);
            globalIllumination.fullResolutionSS.Override(IsScreenSpaceGlobalIlluminationFullResolution);
        }

        private static void ApplyScreenSpaceEffects(VolumeProfile profile)
        {
            ScreenSpaceReflection reflection = GetOrAdd<ScreenSpaceReflection>(profile);
            reflection.enabled.Override(true);
            reflection.enabledTransparent.Override(IsWaterScreenSpaceReflectionEnabled);
            ApplyContactShadows(profile);
        }

        private static void ApplyContactShadows(VolumeProfile profile)
        {
            ContactShadows contactShadows = GetOrAdd<ContactShadows>(profile);
            contactShadows.enable.Override(true);
            contactShadows.length.Override(ContactShadowLengthMeters);
            contactShadows.maxDistance.Override(ContactShadowMaxDistanceMeters);
            contactShadows.fadeDistance.Override(ContactShadowFadeDistanceMeters);
            contactShadows.opacity.Override(ContactShadowOpacity);
            contactShadows.quality.Override((int)ScalableSettingLevelParameter.Level.High);
        }

        private static void ApplyWater(VolumeProfile profile)
        {
            GetOrAdd<WaterRendering>(profile).enable.Override(true);
        }

        private static void ApplyPostProcessing(VolumeProfile profile)
        {
            GetOrAdd<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
            GetOrAdd<Bloom>(profile).intensity.Override(BloomIntensity);
            GetOrAdd<Vignette>(profile).intensity.Override(VignetteIntensity);

            // Off: HDRP's default profile blurs the whole town whenever the camera pans, and it costs 0.7 ms at 4K.
            GetOrAdd<MotionBlur>(profile).intensity.Override(NoMotionBlur);

            // Off: from the RTS camera any focal blur reads as a smeared screen when zooming, not as depth.
            GetOrAdd<DepthOfField>(profile).focusMode.Override(DepthOfFieldMode.Off);
        }

        private static void ApplyGrading(VolumeProfile profile)
        {
            ColorAdjustments colorAdjustments = GetOrAdd<ColorAdjustments>(profile);
            colorAdjustments.contrast.Override(ContrastPercent);
            colorAdjustments.saturation.Override(SaturationPercent);
            GetOrAdd<WhiteBalance>(profile).temperature.Override(WhiteBalanceTemperature);

            GoldenTint.Apply(GetOrAdd<SplitToning>(profile), ColorGrade.DefaultGoldenTintPercent / ColorGrade.MaxPercent);

            FilmGrain filmGrain = GetOrAdd<FilmGrain>(profile);
            filmGrain.type.Override(FilmGrainLookup.Thin1);
            filmGrain.intensity.Override(FilmGrainIntensity);
        }

        private static T GetOrAdd<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T existing))
            {
                return existing;
            }

            T component = profile.Add<T>();
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

    }
}
