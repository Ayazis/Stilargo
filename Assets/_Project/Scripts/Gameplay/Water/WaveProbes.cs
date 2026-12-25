using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Gameplay.Water
{
    /// <summary>
    /// Asks the graphics card how the water stands round everything afloat. The answer comes a few frames later, which
    /// heavy hulls hide, and nothing ever waits for it.
    /// </summary>
    internal sealed class WaveProbes : IDisposable
    {
        private const int MaxPlaces = WaveDisturbances.MaxHulls * FloatingBody.PlaceCount;
        private const int PlaceBytes = 2 * sizeof(float);
        private const int HeightBytes = 4 * sizeof(float);

        private readonly GraphicsBuffer _places = new GraphicsBuffer(GraphicsBuffer.Target.Structured, MaxPlaces, PlaceBytes);
        private readonly GraphicsBuffer _heights = new GraphicsBuffer(GraphicsBuffer.Target.Structured, MaxPlaces, HeightBytes);
        private readonly List<Vector2> _asked = new List<Vector2>();
        private readonly List<FloatingBody> _askers = new List<FloatingBody>();
        private bool _isWaiting;
        private bool _isDisposed;

        public void Ask(WaveField waves, IReadOnlyList<FloatingBody> afloat)
        {
            if (_isWaiting || afloat.Count == 0)
            {
                return;
            }

            _asked.Clear();
            _askers.Clear();
            for (int index = 0; index < afloat.Count && index < WaveDisturbances.MaxHulls; index++)
            {
                _askers.Add(afloat[index]);
                afloat[index].AddPlaces(_asked, waves.Grid.Water);
            }

            _places.SetData(_asked);
            waves.ReadHeights(_places, _heights, _asked.Count);
            _isWaiting = true;
            AsyncGPUReadback.Request(_heights, _asked.Count * HeightBytes, 0, OnAnswered);
        }

        public void Dispose()
        {
            _isDisposed = true;
            _places.Dispose();
            _heights.Dispose();
        }

        private void OnAnswered(AsyncGPUReadbackRequest request)
        {
            _isWaiting = false;
            if (_isDisposed || request.hasError)
            {
                return;
            }

            NativeArray<Vector4> heights = request.GetData<Vector4>();
            for (int index = 0; index < _askers.Count; index++)
            {
                if (_askers[index] != null)
                {
                    _askers[index].Feel(heights.GetSubArray(index * FloatingBody.PlaceCount, FloatingBody.PlaceCount));
                }
            }
        }
    }
}
