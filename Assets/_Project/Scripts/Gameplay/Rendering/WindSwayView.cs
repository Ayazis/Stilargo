using System;
using System.Collections.Generic;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Leans every registered plant round its foot with the wind. One component drives all plants, so there is a
    /// single Update however many trees the town has.
    /// </summary>
    public sealed class WindSwayView : MonoBehaviour
    {
        private const float PhaseScale = 0.013f;

        private readonly List<Transform> _plants = new List<Transform>();
        private readonly List<Quaternion> _restRotations = new List<Quaternion>();
        private readonly List<float> _phases = new List<float>();
        private WindSway _sway;
        private Vector3 _leanAxis;

        public void Construct(WindSettings settings, IEnumerable<Transform> plants)
        {
            if (_sway != null)
            {
                throw new InvalidOperationException($"{nameof(WindSwayView)} is already constructed.");
            }

            _sway = new WindSway(settings ?? throw new ArgumentNullException(nameof(settings)));
            _leanAxis = Vector3.forward;
            foreach (Transform plant in plants ?? throw new ArgumentNullException(nameof(plants)))
            {
                _plants.Add(plant);
                _restRotations.Add(plant.rotation);
                Vector3 position = plant.position;
                _phases.Add(Mathf.Repeat((position.x + position.z) * PhaseScale, 1f));
            }

            enabled = settings.IsEnabled && _plants.Count > 0;
        }

        // The wind blows from the west, so plants lean about the north axis.
        private void Update()
        {
            float time = Time.time;
            for (int i = 0; i < _plants.Count; i++)
            {
                float lean = _sway.LeanDegrees(time, _phases[i]);
                _plants[i].rotation = Quaternion.AngleAxis(lean, _leanAxis) * _restRotations[i];
            }
        }
    }
}
