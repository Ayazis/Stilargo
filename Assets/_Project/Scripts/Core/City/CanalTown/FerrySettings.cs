using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.City.CanalTown
{
    public sealed class FerrySettings
    {
        // The rowing boat has three thwarts (Tools/Art/build_rowing_boat.py).
        private const int Seats = 3;
        private const float HalfSegment = 0.5f;

        /// <summary>Fractions of the quay to connect by ferry. Empty keeps the banks disconnected.</summary>
        public float[] LandingShares { get; set; } = Array.Empty<float>();

        public int Capacity { get; set; } = Seats;

        public float CrossingSeconds { get; set; } = 22f;

        public float BoardingSeconds { get; set; } = 1f;

        /// <summary>
        /// False: the ferry is a street like any other, so anyone sent across takes it. True: it only takes those who were
        /// told to use it.
        /// </summary>
        public bool IsOnRequest { get; set; }

        public void Validate()
        {
            if (LandingShares == null || LandingShares.Any(share => !(share > 0f && share < 1f)))
            {
                throw new ArgumentException("Ferry landings must lie between the ends of the town quay.");
            }

            if (Capacity < 1 || Capacity > Seats)
            {
                throw new ArgumentException($"A rowing boat can seat 1 to {Seats} passengers.");
            }

            if (!(CrossingSeconds > 0f) || !(BoardingSeconds >= 0f))
            {
                throw new ArgumentException("A ferry needs positive crossing time and non-negative boarding time.");
            }
        }

        /// <summary>Snap each landing to a pair of facing quay steps. Keep bridge abutments clear.</summary>
        public IReadOnlyCollection<float> LandingCentres(Canal canal, float cellSize, float segmentLength)
        {
            var centres = new HashSet<float>();
            foreach (float share in LandingShares)
            {
                float x = (canal.Water.Min.X + share * canal.Water.Width) * cellSize;
                float west = (float)Math.Floor(x / segmentLength) * segmentLength;
                float east = west + segmentLength;
                if (canal.Bridges.Any(bridge => east > bridge * cellSize && west < (bridge + canal.BridgeWidthCells) * cellSize))
                {
                    continue;
                }

                centres.Add(west + HalfSegment * segmentLength);
            }

            return centres;
        }
    }
}
