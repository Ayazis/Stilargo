using System;

namespace Stilargo.Editor.LookContest
{
    /// <summary>What the soldier sees, per ground cell (0 unseen, 255 in sight). Read from JSON by <see cref="UnityEngine.JsonUtility"/>, which needs public fields.</summary>
    [Serializable]
    public sealed class ContestSight
    {
        public float x;
        public float z;
        public int width;
        public int depth;
        public float cell;
        public int[] values;
    }
}
