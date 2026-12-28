using UnityEngine;

namespace Stilargo.Gameplay.Animation
{
    /// <summary>Where the parts of someone who sits have to be, in the world.</summary>
    public struct SeatedPose
    {
        /// <summary>The middle of the hips.</summary>
        public Vector3 Hips;

        /// <summary>The direction they look in, along the seat's level.</summary>
        public Vector3 Forward;

        public Vector3 LeftFoot;
        public Vector3 RightFoot;
        public Vector3 LeftHand;
        public Vector3 RightHand;

        /// <summary>How far the upper body leans forward; negative is back.</summary>
        public float LeanDegrees;

        /// <summary>0 standing, 1 seated.</summary>
        public float Sitting;

        /// <summary>0 leaves the hands where the clip has them.</summary>
        public float Holding;
    }
}
