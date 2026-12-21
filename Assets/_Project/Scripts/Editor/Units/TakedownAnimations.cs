using UnityEditor;

namespace Stilargo.Editor.Units
{
    /// <summary>Puts the takedown clips into both saved controllers without rebuilding the avatar prefabs.</summary>
    public static class TakedownAnimations
    {
        [MenuItem("Stilargo/Add Takedown Animations")]
        public static void Add()
        {
            UnitAnimatorAsset.LoadOrCreate();
            MutantAnimatorAsset.AddMissingStates();
        }
    }
}
