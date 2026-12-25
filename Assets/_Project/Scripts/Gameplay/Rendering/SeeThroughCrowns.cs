using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Tells the leaf shader (<c>Art/Shaders/SeeThroughCrowns.hlsl</c>) where the units are that the player can see, so
    /// the leaves between them and the camera dissolve. A unit hidden by the fog of war is never passed on: a hole in a
    /// tree would give it away.
    /// </summary>
    public sealed class SeeThroughCrowns : MonoBehaviour
    {
        // As in the shader.
        private const int MaxUnits = 32;
        private const float ChestHeightMetres = 1f;

        private static readonly int UnitsProperty = Shader.PropertyToID("_SeenUnits");
        private static readonly int CountProperty = Shader.PropertyToID("_SeenUnitCount");

        private readonly List<(Transform Unit, Func<bool> IsSeen)> _units = new List<(Transform, Func<bool>)>();
        private readonly Vector4[] _seen = new Vector4[MaxUnits];
        private float _radiusMetres;

        public void Construct(float radiusMetres)
        {
            if (!(radiusMetres > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(radiusMetres), radiusMetres, "Must be above zero.");
            }

            _radiusMetres = radiusMetres;
        }

        /// <param name="unit">Followed until it is destroyed; passed over while it is inactive.</param>
        /// <param name="isSeen">Whether the player can see it now.</param>
        public void Follow(Transform unit, Func<bool> isSeen)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            _units.Add((unit, isSeen ?? throw new ArgumentNullException(nameof(isSeen))));
        }

        private void LateUpdate()
        {
            _units.RemoveAll(followed => followed.Unit == null);
            int count = 0;
            foreach ((Transform unit, Func<bool> isSeen) in _units.Where(followed => followed.Unit.gameObject.activeInHierarchy))
            {
                if (count == MaxUnits)
                {
                    break;
                }

                if (isSeen())
                {
                    Vector3 chest = unit.position + (Vector3.up * ChestHeightMetres);
                    _seen[count] = new Vector4(chest.x, chest.y, chest.z, _radiusMetres);
                    count++;
                }
            }

            Shader.SetGlobalVectorArray(UnitsProperty, _seen);
            Shader.SetGlobalFloat(CountProperty, count);
        }

        private void OnDisable()
        {
            Shader.SetGlobalFloat(CountProperty, 0f);
        }
    }
}
