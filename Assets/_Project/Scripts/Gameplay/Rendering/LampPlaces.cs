using System.Collections.Generic;
using System.Linq;
using Stilargo.Gameplay.City;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Where the town's lamps burn: in every street lamp and on the four posts of each bridge.</summary>
    public static class LampPlaces
    {
        // The middle of the lantern glass, in the models' own space (Tools/Art/build_street_props.py, build_bridge.py).
        private static readonly Vector3 StreetLampGlass = new Vector3(0f, 3.55f, 0f);
        private static readonly Vector3 BridgeLampGlass = new Vector3(2.17f, 2.7f, 6.55f);

        public static IReadOnlyList<Vector3> In(CitySpawner city)
        {
            IEnumerable<Vector3> streets = city.StreetLamps().Select(lamp => lamp.TransformPoint(StreetLampGlass));
            IEnumerable<Vector3> bridges = city.Bridges().SelectMany(OnBridge);
            return streets.Concat(bridges).ToList();
        }

        private static IEnumerable<Vector3> OnBridge(Transform bridge)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float end in new[] { -1f, 1f })
                {
                    yield return bridge.TransformPoint(Vector3.Scale(BridgeLampGlass, new Vector3(side, 1f, end)));
                }
            }
        }
    }
}
