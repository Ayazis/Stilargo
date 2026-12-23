using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Stilargo.Editor.Builds
{
    /// <summary>
    /// Builds a development player next to the normal one, for measuring: only development players report how long the
    /// GPU spends on each render pass, which the photo tour then logs per shot. Batch:
    /// <c>-executeMethod Stilargo.Editor.Builds.PerformancePlayer.Build</c>.
    /// </summary>
    public static class PerformancePlayer
    {
        private const string PlayerPath = "Builds/Performance/Stilargo.exe";

        [MenuItem("Stilargo/Build Performance Player")]
        public static void Build()
        {
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = PlayerPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            };
            BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"The performance player failed to build: {summary.result}, {summary.totalErrors} errors.");
            }

            Debug.Log($"Performance player built: {PlayerPath}");
        }
    }
}
