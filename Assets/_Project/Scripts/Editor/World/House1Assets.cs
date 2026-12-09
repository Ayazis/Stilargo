using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// The Blender-built House 1 (<c>Tools/Art/build_house_1.py</c>, from <c>ConceptArt/CanalTown/House_1.png</c>) as a
    /// prefab, with the kit's baked-building looks (<see cref="BakedBuildingLooks"/>).
    /// </summary>
    public static class House1Assets
    {
        private const string Model = "House1";

        public static GameObject LoadOrCreatePrefab()
        {
            return new BlenderHouseAssets(Model, "Tools/Art/build_house_1.py", BakedBuildingLooks.For(Model)).LoadOrCreatePrefab();
        }

        /// <summary>
        /// Re-applies House 1's materials and prefab after the model or its looks change, without regenerating the
        /// shared <c>World.prefab</c> (batch: <c>-executeMethod Stilargo.Editor.World.House1Assets.Rebuild</c>).
        /// </summary>
        [MenuItem("Stilargo/Rebuild House 1")]
        public static void Rebuild()
        {
            LoadOrCreatePrefab();
            AssetDatabase.SaveAssets();
        }
    }
}
