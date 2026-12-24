using System;

namespace Stilargo.Editor.LookContest
{
    /// <summary>A mesh the web version makes in code: loose triangles in world space. Read from JSON by <see cref="UnityEngine.JsonUtility"/>, which needs public fields.</summary>
    [Serializable]
    public sealed class ContestMesh
    {
        public string material;
        public bool town;
        public bool house;
        public float[] positions;
        public float[] normals;
        public float[] uvs;
        public float[] colors;
    }
}
