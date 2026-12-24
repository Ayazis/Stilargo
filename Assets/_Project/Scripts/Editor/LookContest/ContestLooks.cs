using System;

namespace Stilargo.Editor.LookContest
{
    /// <summary>The looks: one for the town views, one for the house view. Read from JSON by <see cref="UnityEngine.JsonUtility"/>, which needs public fields.</summary>
    [Serializable]
    public sealed class ContestLooks
    {
        public ContestLook town;
        public ContestLook house;
    }
}
