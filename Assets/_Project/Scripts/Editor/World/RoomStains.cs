using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Editor.Rendering;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// Damp, dirt and rust on the first house's walls and floors, as HDRP decals (<c>Tools/Art/make_stain_decals.py</c>).
    /// The wall is behind a stain and the room in front of it, as for the props.
    /// </summary>
    internal sealed class RoomStains
    {
        private const string DampA = "StainDampA";
        private const string DampB = "StainDampB";
        private const string Corner = "StainCorner";
        private const string RustTexture = "stain_rust";
        private const float Half = 0.5f;

        // Deep enough to reach uneven boards and broken plaster, too shallow to paint what stands in front.
        private const float ReachMetres = 0.24f;
        private const float DrawDistanceMetres = 120f;
        private const float DampWidthMetres = 2f;
        private const float DampFloorMetres = 0.9f;
        private const float DampWallMetres = 1.1f;
        private const float CornerMetres = 2f;

        // Half the size of the corner spot in RoomDressing.json: from its middle to the corner itself.
        private const float CornerSpotMetres = 0.25f;

        private static readonly Dictionary<string, string> Textures = new Dictionary<string, string>
        {
            { DampA, "stain_damp_a" },
            { DampB, "stain_damp_b" },
            { Corner, "stain_corner" },
        };

        private readonly string _folder;

        public RoomStains(string folder)
        {
            _folder = folder;
        }

        public static IReadOnlyList<string> Ids => Textures.Keys.ToList();

        public void Lay(GameObject root, string id)
        {
            Material material = MaterialFor(Textures[id]);
            if (id == Corner)
            {
                // The corner is behind and to the left of the spot, seen from the wall.
                float offset = (CornerMetres * Half) - CornerSpotMetres;
                OnFloor(root, material, (new Vector3(-offset, 0f, offset), new Vector2(CornerMetres, CornerMetres)));
                return;
            }

            float wall = -CornerSpotMetres;
            OnFloor(root, material, (new Vector3(0f, 0f, wall + (DampFloorMetres * Half)), new Vector2(DampWidthMetres, DampFloorMetres)));
            Project(root, material, new Pose(new Vector3(0f, DampWallMetres * Half, wall), Quaternion.LookRotation(Vector3.back)), new Vector2(DampWidthMetres, DampWallMetres));
        }

        public void LayRust(GameObject root, Vector2 size)
        {
            OnFloor(root, MaterialFor(RustTexture), (Vector3.zero, size));
        }

        /// <summary>A stain on a wall alone; <paramref name="middleMetres"/> is its middle's height from the prefab's origin.</summary>
        public void OnWall(GameObject root, string texture, (Vector2 Size, float MiddleMetres) spot)
        {
            Project(root, MaterialFor(texture), new Pose(Vector3.up * spot.MiddleMetres, Quaternion.LookRotation(Vector3.back)), spot.Size);
        }

        private static void OnFloor(GameObject root, Material material, (Vector3 Middle, Vector2 Size) spot)
        {
            Project(root, material, new Pose(spot.Middle, Quaternion.LookRotation(Vector3.down, Vector3.forward)), spot.Size);
        }

        private static void Project(GameObject root, Material material, Pose pose, Vector2 size)
        {
            var stain = new GameObject(material.name);
            stain.transform.SetParent(root.transform, false);
            stain.transform.SetLocalPositionAndRotation(pose.position, pose.rotation);
            DecalProjector projector = stain.AddComponent<DecalProjector>();
            projector.material = material;
            projector.size = new Vector3(size.x, size.y, ReachMetres);
            projector.pivot = Vector3.zero;
            projector.drawDistance = DrawDistanceMetres;
        }

        private Material MaterialFor(string texture)
        {
            string path = $"{_folder}/{texture}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = HdrpMaterials.CreateDecal(SurfaceTextures.LoadStain(texture), 0f);
                AssetDatabase.CreateAsset(material, path);
            }

            HdrpMaterials.SetDecalOpacity(material, 1f);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
