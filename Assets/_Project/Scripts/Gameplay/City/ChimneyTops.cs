using System;
using System.Collections.Generic;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// Where a building model's chimney pots open, in the model's own frame; baked in the editor from the
    /// <c>.chimneys.json</c> that <c>Tools/Art/canal_kit.py</c> writes next to the FBX.
    /// </summary>
    public sealed class ChimneyTops : MonoBehaviour
    {
        [SerializeField] private Vector3[] _localTops = Array.Empty<Vector3>();

        public void Bake(Vector3[] localTops)
        {
            _localTops = localTops ?? throw new ArgumentNullException(nameof(localTops));
        }

        /// <summary>The pot tops in world space for this placed instance.</summary>
        public IEnumerable<Vector3> WorldTops()
        {
            foreach (Vector3 top in _localTops)
            {
                yield return transform.TransformPoint(top);
            }
        }
    }
}
