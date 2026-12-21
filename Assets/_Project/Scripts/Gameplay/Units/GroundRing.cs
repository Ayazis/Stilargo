using System;
using UnityEngine;

namespace Stilargo.Gameplay.Units
{
    /// <summary>
    /// The ring at an enemy body's feet (see MainSceneCreator). It is hidden, since coloured rings under characters
    /// cluttered the view, but its transform still marks where the feet are.
    /// </summary>
    public static class GroundRing
    {
        private const string RingName = "Enemy Marker";

        public static bool IsRing(Component part)
        {
            return part != null && part.name == RingName;
        }

        public static Transform Of(GameObject body)
        {
            if (body == null)
            {
                throw new ArgumentNullException(nameof(body));
            }

            Transform ring = body.transform.Find(RingName);
            if (ring == null)
            {
                throw new InvalidOperationException($"'{body.name}' has no '{RingName}' child.");
            }

            return ring;
        }

        public static void Hide(GameObject body)
        {
            Of(body).GetComponent<Renderer>().enabled = false;
        }
    }
}
