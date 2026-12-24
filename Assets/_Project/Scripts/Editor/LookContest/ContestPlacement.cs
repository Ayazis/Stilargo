using System;

namespace Stilargo.Editor.LookContest
{
    /// <summary>Where one model stands, and in which views it shows. Read from JSON by <see cref="UnityEngine.JsonUtility"/>, which needs public fields.</summary>
    [Serializable]
    public sealed class ContestPlacement
    {
        public string model;
        public bool town;
        public bool house;
        public float x;
        public float y;
        public float z;
        public float turnRadians;
        public float scaleX;
        public float scaleY;
        public float scaleZ;
    }
}
