using System;
using System.Collections.Generic;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Leans the registered plants near the camera round their foot with the wind. One component drives all plants, so
    /// there is a single Update however many trees the town has. Every plant that moves has to be passed on to the
    /// graphics card again, so the ones too far away to see it stand still.
    /// </summary>
    public sealed class WindSwayView : MonoBehaviour
    {
        private const float PhaseScale = 0.013f;

        private readonly List<Transform> _plants = new List<Transform>();
        private readonly List<Quaternion> _restRotations = new List<Quaternion>();
        private readonly List<Vector3> _feet = new List<Vector3>();
        private readonly List<float> _phases = new List<float>();
        private Transform _viewer;
        private float _reachMetres;
        private WindSway _sway;
        private Vector3 _leanAxis;

        public void Construct(WindSettings settings, Camera viewer, IEnumerable<Transform> plants)
        {
            if (_sway != null)
            {
                throw new InvalidOperationException($"{nameof(WindSwayView)} is already constructed.");
            }

            _sway = new WindSway(settings ?? throw new ArgumentNullException(nameof(settings)));
            _viewer = viewer != null ? viewer.transform : throw new ArgumentNullException(nameof(viewer));
            _reachMetres = settings.SwayReachMetres;
            _leanAxis = Vector3.forward;
            foreach (Transform plant in plants ?? throw new ArgumentNullException(nameof(plants)))
            {
                _plants.Add(plant);
                _restRotations.Add(plant.rotation);
                Vector3 position = plant.position;
                _feet.Add(position);
                _phases.Add(Mathf.Repeat((position.x + position.z) * PhaseScale, 1f));
            }

            enabled = settings.IsEnabled && _plants.Count > 0;
        }

        // The wind blows from the west, so plants lean about the north axis.
        private void Update()
        {
            float time = Time.time;
            Vector3 eye = _viewer.position;
            for (int i = 0; i < _plants.Count; i++)
            {
                if ((_feet[i] - eye).sqrMagnitude > _reachMetres * _reachMetres)
                {
                    continue;
                }

                float lean = _sway.LeanDegrees(time, _phases[i]);
                _plants[i].rotation = Quaternion.AngleAxis(lean, _leanAxis) * _restRotations[i];
            }
        }
    }
}
