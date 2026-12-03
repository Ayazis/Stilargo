using System;
using Stilargo.Core.Training;
using UnityEngine;

namespace Stilargo.Gameplay.Training
{
    /// <summary>Runs the training buildings on game time, so pausing the match pauses training too.</summary>
    public sealed class TrainingTicker : MonoBehaviour
    {
        private TrainingGrounds _grounds;

        public void Construct(TrainingGrounds grounds)
        {
            if (_grounds != null)
            {
                throw new InvalidOperationException($"{nameof(TrainingTicker)} is already constructed.");
            }

            _grounds = grounds ?? throw new ArgumentNullException(nameof(grounds));
        }

        private void Update()
        {
            if (_grounds == null)
            {
                return;
            }

            _grounds.Tick(Time.deltaTime);
        }
    }
}
