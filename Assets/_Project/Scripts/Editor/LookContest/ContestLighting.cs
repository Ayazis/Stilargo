using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Editor.LookContest
{
    /// <summary>Lights the contest scene with a <see cref="ContestLook"/>: sun, sky, lamps, air, mirrors and finish.</summary>
    internal sealed class ContestLighting
    {
        private const string SkyFolder = "Assets/_Project/Art/Skies/";
        private const string FinishShader = "Stilargo/ContestFinish";
        private const float LampRadiusMetres = 0.06f;

        // The lantern's own frame around the bulb would throw the whole street into shadow.
        private const float LampShadowStartMetres = 0.45f;
        private const float ShadowDistanceMetres = 160f;
        private const float CanalHalfWidthMetres = 7f;

        private static readonly int CanalBand = Shader.PropertyToID("_CanalBand");
        private static readonly int WindowGlow = Shader.PropertyToID("_WindowGlow");
        private static readonly int MirrorShare = Shader.PropertyToID("_MirrorShare");
        private static readonly int RippleShare = Shader.PropertyToID("_RippleShare");
        private static readonly int WearAmounts = Shader.PropertyToID("_WearAmounts");

        private readonly Light _sun;
        private readonly Light _lantern;
        private readonly List<Light> _lamps = new List<Light>();
        private readonly VolumeProfile _profile = ScriptableObject.CreateInstance<VolumeProfile>();
        private readonly Material _finish;
        private readonly Material _lampGlass;

        public ContestLighting(ContestLayout layout, ContestStage stage)
        {
            _lampGlass = stage.LampGlass;
            _sun = Create("Sun", LightType.Directional);
            _sun.shadows = LightShadows.Soft;
            HDAdditionalLightData sunData = _sun.GetComponent<HDAdditionalLightData>();
            sunData.useContactShadow.useOverride = true;
            sunData.useContactShadow.@override = true;
            sunData.SetShadowResolutionOverride(true);
            sunData.SetShadowResolution(4096);
            foreach (ContestPoint lamp in layout.lamps)
            {
                _lamps.Add(CreateLamp("Lamp", lamp));
            }

            _lantern = CreateLamp("Lantern", layout.lantern);
            AddVolume();
            _finish = AddFinish(layout.fog);
        }

        public void Apply(ContestLook look, bool isHouse)
        {
            ApplySun(look);
            _lamps.ForEach(lamp => ApplyLamp(lamp, look.lampColor, look.lampCandela, look.lampRangeMetres, look.lampAirShare));
            ApplyLamp(_lantern, look.lanternColor, look.lanternCandela, look.lanternRangeMetres, look.lampAirShare);
            ApplySky(look);
            ApplyAir(look);
            ApplyFinish(look, isHouse);
            Color bulb = ContestSpace.Colour(look.bulbColor).linear * look.bulbNits;
            _lampGlass.SetColor("_EmissiveColor", bulb);
            Shader.SetGlobalVector(CanalBand, new Vector4(0f, CanalHalfWidthMetres));
            Shader.SetGlobalVector(WindowGlow, ContestSpace.Colour(look.windowColor).linear * look.windowNits);
            Shader.SetGlobalFloat(MirrorShare, look.mirrorShare);
            Shader.SetGlobalFloat(RippleShare, look.rippleStrength);
            Shader.SetGlobalVector(WearAmounts, new Vector4(look.dampShare, look.puddleShare, look.puddleSmoothness, look.streetTone));
        }

        private void ApplySun(ContestLook look)
        {
            _sun.transform.rotation = Quaternion.LookRotation(-ContestSpace.Point(look.sunFrom));
            _sun.color = ContestSpace.Colour(look.sunColor);
            _sun.lightUnit = LightUnit.Lux;
            _sun.intensity = look.sunLux;
            _sun.GetComponent<HDAdditionalLightData>().softnessScale = look.sunSoftness;
        }

        private static void ApplyLamp(Light lamp, string colour, float candela, float rangeMetres, float airShare)
        {
            lamp.enabled = candela > 0f;
            if (!lamp.enabled)
            {
                return;
            }

            lamp.color = ContestSpace.Colour(colour);
            lamp.lightUnit = LightUnit.Candela;
            lamp.intensity = candela;
            lamp.range = rangeMetres;
            lamp.GetComponent<HDAdditionalLightData>().volumetricDimmer = airShare;
        }

        private void ApplySky(ContestLook look)
        {
            VisualEnvironment environment = Part<VisualEnvironment>();
            environment.skyType.Override((int)SkyType.HDRI);
            environment.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            HDRISky sky = Part<HDRISky>();
            sky.hdriSky.Override(Sky(look.sky));
            sky.skyIntensityMode.Override(SkyIntensityMode.Multiplier);
            sky.multiplier.Override(look.skyNits);
            sky.rotation.Override(look.skyRotationDegrees);
            IndirectLightingController indirect = Part<IndirectLightingController>();
            indirect.indirectDiffuseLightingMultiplier.Override(look.ambientShare);
            indirect.reflectionLightingMultiplier.Override(look.reflectionShare);
        }

        private void ApplyAir(ContestLook look)
        {
            Fog fog = Part<Fog>();
            fog.enabled.Override(look.hazeMetres > 0f);
            fog.colorMode.Override(FogColorMode.ConstantColor);
            fog.color.Override(ContestSpace.Colour(look.hazeColor).linear * look.hazeNits);
            fog.meanFreePath.Override(Mathf.Max(1f, look.hazeMetres));
            fog.baseHeight.Override(0f);
            fog.maximumHeight.Override(look.hazeHeightMetres);
            fog.enableVolumetricFog.Override(look.isAirVolumetric);
            fog.albedo.Override(ContestSpace.Colour(look.airColor));
            fog.anisotropy.Override(look.airForwardScatter);
            fog.depthExtent.Override(Mathf.Max(1f, look.airDepthMetres));
        }

        private void ApplyFinish(ContestLook look, bool isHouse)
        {
            Exposure exposure = Part<Exposure>();
            exposure.mode.Override(ExposureMode.Fixed);
            exposure.fixedExposure.Override(look.exposureEv);
            Part<Tonemapping>().mode.Override(TonemappingMode.ACES);
            Bloom bloom = Part<Bloom>();
            bloom.intensity.Override(look.bloom);
            bloom.scatter.Override(look.bloomSpread);
            Part<Vignette>().intensity.Override(look.vignette);
            ColorAdjustments colours = Part<ColorAdjustments>();
            colours.contrast.Override(look.contrastPercent);
            colours.saturation.Override(look.saturationPercent);
            Part<ScreenSpaceAmbientOcclusion>().intensity.Override(look.occlusion);
            GlobalIllumination bounce = Part<GlobalIllumination>();
            bounce.enable.Override(look.isBounceLightOn);
            bounce.quality.Override((int)ScalableSettingLevelParameter.Level.High);
            _finish.SetFloat("_IsSightLimited", isHouse ? 1f : 0f);
            _finish.SetFloat("_GradeStrength", look.gradeStrength);
        }

        private T Part<T>() where T : VolumeComponent
        {
            return _profile.TryGet(out T part) ? part : _profile.Add<T>();
        }

        private static Cubemap Sky(string name)
        {
            string path = $"{SkyFolder}{name}/{name}.hdr";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"No sky at {path}. Run Tools/LookContest/make_skies.py.");
            }

            if (importer.textureShape != TextureImporterShape.TextureCube)
            {
                importer.textureShape = TextureImporterShape.TextureCube;
                importer.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Cubemap>(path);
        }

        private static Light Create(string name, LightType type)
        {
            var item = new GameObject(name);
            item.AddHDLight(type);
            return item.GetComponent<Light>();
        }

        private static Light CreateLamp(string name, ContestPoint at)
        {
            Light lamp = Create(name, LightType.Point);
            lamp.transform.position = ContestSpace.Point(at);
            HDAdditionalLightData data = lamp.GetComponent<HDAdditionalLightData>();
            data.shapeRadius = LampRadiusMetres;
            data.EnableShadows(true);
            data.shadowNearPlane = LampShadowStartMetres;
            data.SetShadowResolutionOverride(true);
            data.SetShadowResolution(1024);
            return lamp;
        }

        private void AddVolume()
        {
            var item = new GameObject("Contest look");
            Volume volume = item.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            volume.sharedProfile = _profile;
            HDShadowSettings shadows = Part<HDShadowSettings>();
            shadows.maxShadowDistance.Override(ShadowDistanceMetres);
            shadows.cascadeShadowSplitCount.Override(4);
            ContactShadows contact = Part<ContactShadows>();
            contact.enable.Override(true);
            contact.length.Override(0.4f);
            contact.maxDistance.Override(80f);
            Part<ScreenSpaceReflection>().enabled.Override(true);
            Part<MotionBlur>().intensity.Override(0f);
            Part<DepthOfField>().focusMode.Override(DepthOfFieldMode.Off);
            Part<VolumetricClouds>().enable.Override(false);
        }

        private static Material AddFinish(ContestSight sight)
        {
            var finish = new Material(Shader.Find(FinishShader));
            finish.SetTexture("_SightMap", SightMap(sight));
            finish.SetVector("_SightArea", new Vector4(sight.x, sight.z, sight.width * sight.cell, sight.depth * sight.cell));
            var item = new GameObject("Finish");
            CustomPassVolume passes = item.AddComponent<CustomPassVolume>();
            passes.isGlobal = true;
            passes.injectionPoint = CustomPassInjectionPoint.AfterPostProcess;
            AddPass(passes, finish, "Finish", CustomPass.TargetBuffer.Custom);
            AddPass(passes, finish, "CopyBack", CustomPass.TargetBuffer.Camera);
            return finish;
        }

        private static void AddPass(CustomPassVolume passes, Material finish, string shaderPass, CustomPass.TargetBuffer target)
        {
            var pass = (FullScreenCustomPass)passes.AddPassOfType<FullScreenCustomPass>();
            pass.name = shaderPass;
            pass.fullscreenPassMaterial = finish;
            pass.materialPassName = shaderPass;
            pass.targetColorBuffer = target;
            pass.targetDepthBuffer = CustomPass.TargetBuffer.None;
        }

        private static Texture2D SightMap(ContestSight sight)
        {
            var map = new Texture2D(sight.width, sight.depth, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp };
            byte[] values = Array.ConvertAll(sight.values, value => (byte)value);
            map.SetPixelData(values, 0);
            map.Apply(false);
            return map;
        }
    }
}
