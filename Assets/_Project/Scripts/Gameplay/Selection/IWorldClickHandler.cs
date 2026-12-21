using UnityEngine;

namespace Stilargo.Gameplay.Selection
{
    /// <summary>Gets each left click on the world before it changes the selection.</summary>
    public interface IWorldClickHandler
    {
        /// <summary>True when the click was used, so the selection stays as it is.</summary>
        bool TryHandleClick(Ray pointerRay);
    }
}
