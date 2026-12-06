using System;
using System.Collections;
using System.Collections.Generic;
using Stilargo.Core.City;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// One box reflection probe over every city block, captured once after the town and the match's lighting are in
    /// place. Windows, wet cobbles and the water then reflect the street they stand in instead of only the sky.
    /// </summary>
    public sealed class BlockReflectionProbes : MonoBehaviour
    {
        private const float Half = 0.5f;
        private const float Twice = 2f;

        // Street reflections are blurry and small on screen; low-resolution cubes keep every block's probe in the cache.
        private const CubeReflectionResolution CubeResolution = CubeReflectionResolution.CubeReflectionResolution128;

        private readonly List<HDAdditionalReflectionData> _probes = new List<HDAdditionalReflectionData>();

        public void Construct(CityLayout layout, float heightMetres, float blendDistanceMetres)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            if (_probes.Count > 0)
            {
                throw new InvalidOperationException($"{nameof(BlockReflectionProbes)} is already constructed.");
            }

            foreach (GridRect block in layout.Blocks)
            {
                _probes.Add(CreateProbe(block, layout.CellSize, heightMetres, blendDistanceMetres));
            }

            Debug.Log($"Block reflection probes: {_probes.Count}.");
            StartCoroutine(CaptureAfterFirstFrame());
        }

        // Probes rendered on the first frame would miss the volumes and lights that register during start-up.
        private IEnumerator CaptureAfterFirstFrame()
        {
            yield return null;
            foreach (HDAdditionalReflectionData probe in _probes)
            {
                probe.RequestRenderNextUpdate();
            }
        }

        private HDAdditionalReflectionData CreateProbe(GridRect block, float cellSize, float heightMetres, float blendDistanceMetres)
        {
            var probeObject = new GameObject($"Reflection Probe {block.Min.X},{block.Min.Y}");
            probeObject.transform.SetParent(transform, false);
            float width = block.Width * cellSize;
            float depth = block.Height * cellSize;
            probeObject.transform.position = new Vector3((block.Min.X * cellSize) + (width * Half), heightMetres, (block.Min.Y * cellSize) + (depth * Half));

            probeObject.AddComponent<ReflectionProbe>();
            HDAdditionalReflectionData probe = probeObject.GetComponent<HDAdditionalReflectionData>();
            if (probe == null)
            {
                probe = probeObject.AddComponent<HDAdditionalReflectionData>();
            }

            probe.mode = UnityEngine.Rendering.HighDefinition.ProbeSettings.Mode.Realtime;
            probe.realtimeMode = UnityEngine.Rendering.HighDefinition.ProbeSettings.RealtimeMode.OnDemand;
            probe.settingsRaw.cubeResolution.useOverride = true;
            probe.settingsRaw.cubeResolution.@override = CubeResolution;
            float boxHeight = heightMetres * Twice;
            float blend = blendDistanceMetres;
            probe.influenceVolume.shape = InfluenceShape.Box;
            probe.influenceVolume.boxSize = new Vector3(width + (blend * Twice), boxHeight, depth + (blend * Twice));
            probe.influenceVolume.boxBlendDistancePositive = new Vector3(blend, 0f, blend);
            probe.influenceVolume.boxBlendDistanceNegative = new Vector3(blend, 0f, blend);
            return probe;
        }
    }
}
