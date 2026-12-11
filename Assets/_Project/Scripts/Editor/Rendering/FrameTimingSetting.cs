using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// Turns on Frame Timing Stats in the Player settings. Release players only measure the CPU threads' times and the
    /// wait on the GPU that the photo tour logs per shot (<c>FrameTimingManager</c>) with it on; its own cost is a few
    /// timestamps a frame (batch: <c>-executeMethod Stilargo.Editor.Rendering.FrameTimingSetting.Enable</c>).
    /// </summary>
    public static class FrameTimingSetting
    {
        [MenuItem("Stilargo/Enable Frame Timing Stats (photo tour timings)")]
        public static void Enable()
        {
            PlayerSettings.enableFrameTimingStats = true;
            AssetDatabase.SaveAssets();
            Debug.Log("Frame Timing Stats on: photo tours log where each shot's frame time goes.");
        }
    }
}
