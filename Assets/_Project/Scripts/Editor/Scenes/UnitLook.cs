using UnityEngine;

namespace Stilargo.Editor.Scenes
{
    /// <summary>What a unit is built from: its avatar prefab and path material, grouped so unit creation stays within three parameters.</summary>
    internal readonly struct UnitLook
    {
        public UnitLook(GameObject avatar, Material path)
        {
            Avatar = avatar;
            Path = path;
        }

        public GameObject Avatar { get; }

        public Material Path { get; }
    }
}
