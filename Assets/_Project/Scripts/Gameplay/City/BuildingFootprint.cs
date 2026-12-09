using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// The outline of a building's walls at ground level, in the model's own space, measured from its mesh when its
    /// prefab is built (meshes can't be read at runtime). <see cref="InWorld"/> gives it on the map where the building stands.
    /// </summary>
    public sealed class BuildingFootprint : MonoBehaviour
    {
        [SerializeField] private Vector2 _min;
        [SerializeField] private Vector2 _max;

        /// <summary>Stores the footprint in the model's own space (x, z); called by the prefab builder.</summary>
        public void Assign(Footprint local)
        {
            _min = new Vector2(local.MinX, local.MinZ);
            _max = new Vector2(local.MaxX, local.MaxZ);
        }

        /// <summary>The footprint on the map: the corners placed by the building's transform (turned in quarter turns).</summary>
        public Footprint InWorld()
        {
            Vector3 a = transform.TransformPoint(new Vector3(_min.x, 0f, _min.y));
            Vector3 b = transform.TransformPoint(new Vector3(_max.x, 0f, _max.y));
            return new Footprint(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
        }
    }
}
