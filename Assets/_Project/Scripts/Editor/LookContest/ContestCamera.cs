using System;

namespace Stilargo.Editor.LookContest
{
    /// <summary>A fixed camera both versions share. Read from JSON by <see cref="UnityEngine.JsonUtility"/>, which needs public fields.</summary>
    [Serializable]
    public sealed class ContestCamera
    {
        public string name;
        public bool house;
        public ContestPoint eye;
        public ContestPoint target;
    }
}
