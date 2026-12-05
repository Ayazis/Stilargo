using UnityEngine;

namespace Stilargo.Editor.Rendering
{
    /// <summary>One triangle of a mesh while <see cref="CoplanarFaceFix"/> sorts out faces that share a plane.</summary>
    internal sealed class CoplanarFace
    {
        public CoplanarFace(int submesh, int a, int b, int c)
        {
            Submesh = submesh;
            A = a;
            B = b;
            C = c;
        }

        public int Submesh { get; }

        public int A { get; set; }

        public int B { get; set; }

        public int C { get; set; }

        /// <summary>Unit normal of the face; zero for a degenerate face.</summary>
        public Vector3 Normal { get; set; }

        /// <summary>Which shared facing of <see cref="PlaneIndex"/> the face has.</summary>
        public int Facing { get; set; }

        /// <summary>Distance of the face from the origin along its shared facing, before any move back.</summary>
        public float PlaneDistance { get; set; }

        /// <summary>The plane the face is filed in.</summary>
        public FacePlane Plane { get; set; }

        /// <summary>Middle of the face, before any move back.</summary>
        public Vector3 Centroid { get; set; }

        public float Area { get; set; }

        public bool IsDegenerate => Area <= 0f;

        public bool IsRemoved { get; set; }

        /// <summary>How many recess steps the face has moved back along its normal.</summary>
        public int RecessSteps { get; set; }

        public bool IsRecessed => RecessSteps > 0;
    }
}
