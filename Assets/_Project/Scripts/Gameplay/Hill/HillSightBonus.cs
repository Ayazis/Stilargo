using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Hill;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Hill
{
    /// <summary>Gives a unit the hill's extra sight while it stands on the hill.</summary>
    public sealed class HillSightBonus : IPositionBonusSource
    {
        private readonly HillControl _hill;
        private readonly Transform _transform;

        public HillSightBonus(HillControl hill, Transform transform)
        {
            if (transform == null)
            {
                throw new ArgumentNullException(nameof(transform));
            }

            _hill = hill ?? throw new ArgumentNullException(nameof(hill));
            _transform = transform;
        }

        public PositionBonus CurrentBonus => _hill.Zone.Contains(_transform.position.ToNumerics())
            ? new PositionBonus(0f, _hill.Settings.SightBonusMetres, CombatProtection.None)
            : PositionBonus.None;
    }
}
