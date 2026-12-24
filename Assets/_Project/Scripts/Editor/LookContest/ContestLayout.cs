using System;

namespace Stilargo.Editor.LookContest
{
    /// <summary>The scene of both references, exported by Tools/LookContest/export_layout.mjs. Read from JSON by <see cref="UnityEngine.JsonUtility"/>, which needs public fields.</summary>
    [Serializable]
    public sealed class ContestLayout
    {
        public ContestPlacement[] placements;
        public ContestMesh[] meshes;
        public ContestSurface[] surfaces;
        public ContestCamera[] cameras;
        public ContestPoint[] lamps;
        public ContestPoint lantern;
        public ContestPoint ring;
        public ContestSight fog;
    }
}
