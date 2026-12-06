using System;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Creates HDRP decal projectors under one parent, centred on their pose, each named after its material.</summary>
    public sealed class DecalPlacer
    {
        private const float DrawDistanceMetres = 400f;

        private readonly Transform _parent;

        public DecalPlacer(Transform parent)
        {
            _parent = parent != null ? parent : throw new ArgumentNullException(nameof(parent));
        }

        /// <summary>A box of <paramref name="size"/> (width, height, depth along the projection) centred on <paramref name="pose"/>.</summary>
        public DecalProjector Place(Material material, Pose pose, Vector3 size)
        {
            var decalObject = new GameObject(material.name);
            decalObject.transform.SetParent(_parent, false);
            decalObject.transform.SetPositionAndRotation(pose.position, pose.rotation);
            DecalProjector projector = decalObject.AddComponent<DecalProjector>();
            projector.material = material;
            projector.size = size;
            projector.pivot = Vector3.zero;
            projector.drawDistance = DrawDistanceMetres;
            return projector;
        }
    }
}
