using System;

namespace Stilargo.Editor.LookContest
{
    /// <summary>How the web version draws one material. Read from JSON by <see cref="UnityEngine.JsonUtility"/>, which needs public fields.</summary>
    [Serializable]
    public sealed class ContestSurface
    {
        public string name;
        public string sheet;
        public float metres;
        public string tint;
        public string kind;
        public string wear;
    }
}
