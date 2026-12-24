using System;

namespace Stilargo.Editor.LookContest
{
    /// <summary>A point or direction in Three.js space. Read from JSON by <see cref="UnityEngine.JsonUtility"/>, which needs public fields.</summary>
    [Serializable]
    public sealed class ContestPoint
    {
        public float x;
        public float y;
        public float z;
    }
}
