using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Debug = UnityEngine.Debug;

namespace Stilargo.Editor.LookContest
{
    /// <summary>
    /// Takes one round of look-contest shots from the web references' cameras, without building a player. Batch:
    /// <c>-executeMethod Stilargo.Editor.LookContest.ContestShots.Take -contestOut Builds/LookContest/round01</c>, plus
    /// <c>-contestViews waterline,house_start</c> for some of them. Needs <c>Builds/LookContest/layout.json</c>
    /// (<c>Tools/LookContest/export_layout.mjs</c>).
    /// </summary>
    public static class ContestShots
    {
        private const string LayoutPath = "Builds/LookContest/layout.json";
        private const string LooksPath = "Tools/LookContest/looks.json";
        private const string OutArgument = "-contestOut";
        private const string ViewsArgument = "-contestViews";
        private const int Width = 1600;
        private const int Height = 900;
        private const float FieldOfViewDegrees = 44f;
        private const float NearMetres = 0.12f;
        private const float FarMetres = 400f;

        // Enough for temporal anti-aliasing, volumetric air and bounce light to settle.
        private const int FramesPerShot = 32;
        private const float SecondsPerFrame = 1f / 60f;

        private static readonly int WearTime = Shader.PropertyToID("_WearTime");

        public static void Take()
        {
            // HDRP changes the detail bias while a camera draws outside play mode, and Unity would save that to the project.
            float detailBias = QualitySettings.lodBias;
            try
            {
                TakeRound();
            }
            finally
            {
                QualitySettings.lodBias = detailBias;
            }
        }

        private static void TakeRound()
        {
            string folder = Argument(OutArgument) ?? throw new ArgumentException($"Give {OutArgument} <folder>.");
            string[] views = Argument(ViewsArgument)?.Split(',');
            ShaderUtil.allowAsyncCompilation = false;
            var clock = Stopwatch.StartNew();
            var layout = JsonUtility.FromJson<ContestLayout>(File.ReadAllText(LayoutPath));
            var looks = JsonUtility.FromJson<ContestLooks>(File.ReadAllText(LooksPath));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var stage = new ContestStage(layout);
            var lighting = new ContestLighting(layout, stage);
            ContestMirror[] mirrors =
            {
                new ContestMirror(stage.Water, ContestStage.WaterHeightMetres),
                new ContestMirror(stage.Paving, ContestStage.StreetHeightMetres)
            };
            Debug.Log($"[LookContest] scene ready after {clock.Elapsed.TotalSeconds:0.0} s");
            Directory.CreateDirectory(folder);
            foreach (ContestCamera view in layout.cameras.Where(view => views == null || views.Contains(view.name)))
            {
                stage.Show(view.house);
                lighting.Apply(view.house ? looks.house : looks.town, view.house);
                // Inside the house no water or puddle is in sight.
                Shoot(view, view.house ? Array.Empty<ContestMirror>() : mirrors, Path.Combine(folder, view.name + ".png"));
                Debug.Log($"[LookContest] saved {view.name} after {clock.Elapsed.TotalSeconds:0.0} s");
            }
        }

        private static void Shoot(ContestCamera view, ContestMirror[] mirrors, string path)
        {
            var target = new RenderTexture(Width, Height, 24, GraphicsFormat.R8G8B8A8_SRGB);
            Camera camera = CreateCamera(view, target);
            List<RenderTexture> reflections = mirrors.Select(mirror => mirror.Draw(camera)).ToList();
            for (int frame = 0; frame < FramesPerShot; frame++)
            {
                Shader.SetGlobalFloat(WearTime, frame * SecondsPerFrame);
                camera.Render();
                // The sky's light on the scene arrives by readback, which never finishes by itself inside one editor call.
                AsyncGPUReadback.WaitAllRequests();
            }

            Save(target, path);
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
            target.Release();
            reflections.ForEach(reflection => reflection.Release());
        }

        private static Camera CreateCamera(ContestCamera view, RenderTexture target)
        {
            var item = new GameObject(view.name);
            Vector3 eye = ContestSpace.Point(view.eye);
            item.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(ContestSpace.Point(view.target) - eye));
            Camera camera = item.AddComponent<Camera>();
            camera.enabled = false;
            camera.fieldOfView = FieldOfViewDegrees;
            camera.nearClipPlane = NearMetres;
            camera.farClipPlane = FarMetres;
            camera.targetTexture = target;
            HDAdditionalCameraData data = item.GetComponent<HDAdditionalCameraData>();
            if (data == null)
            {
                data = item.AddComponent<HDAdditionalCameraData>();
            }

            data.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            data.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High;
            return camera;
        }

        private static void Save(RenderTexture source, string path)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = source;
            var picture = new Texture2D(source.width, source.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            picture.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(path, picture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(picture);
        }

        private static string Argument(string name)
        {
            List<string> arguments = Environment.GetCommandLineArgs().ToList();
            int index = arguments.IndexOf(name);
            return index >= 0 && index + 1 < arguments.Count ? arguments[index + 1] : null;
        }
    }
}
