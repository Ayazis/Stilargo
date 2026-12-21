using Stilargo.Core.Hud;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Stilargo.UI.Hud
{
    /// <summary>Starts over by loading the game scene again, so every installer builds a fresh match.</summary>
    internal sealed class SceneRestarter : IGameRestarter
    {
        private const float NormalTimeScale = 1f;

        public void Restart()
        {
            // Time scale outlives the scene; a popup that was open under the menu must not leave the new game frozen.
            Time.timeScale = NormalTimeScale;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
