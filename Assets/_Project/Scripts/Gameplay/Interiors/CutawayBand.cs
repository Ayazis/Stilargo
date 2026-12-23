using System;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// A stone band between two storeys. It belongs to the upper one: it shows at the foot of that storey's walls, cut
    /// down or not, and goes when only the storey below is viewed, or it would frame the open rooms like a picture.
    /// </summary>
    public sealed class CutawayBand : ICutawayPart
    {
        private readonly GameObject _band;

        public CutawayBand(GameObject band, int upperFloor, Facing outward)
        {
            _band = band != null ? band : throw new ArgumentNullException(nameof(band));
            Floor = upperFloor;
            Outward = outward;
        }

        public int Floor { get; }

        public Facing Outward { get; }

        public void Hide()
        {
            _band.SetActive(false);
        }

        public void Restore()
        {
            _band.SetActive(true);
        }

        public void Cut(float cutHeight)
        {
            _band.SetActive(true);
        }
    }
}
