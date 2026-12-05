using System.Collections.Generic;
using UnityEngine;

namespace Stilargo.Editor.Rendering
{
    /// <summary>Faces that lie in one plane, within the tolerances of <see cref="PlaneIndex"/>.</summary>
    internal sealed class FacePlane
    {
        public FacePlane(Vector3 normal, float distance)
        {
            Normal = normal;
            Distance = distance;
        }

        /// <summary>The shared normal of the plane's facing; its faces are laid flat along it.</summary>
        public Vector3 Normal { get; }

        public float Distance { get; }

        public List<CoplanarFace> Faces { get; } = new List<CoplanarFace>();
    }
}
