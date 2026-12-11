using System;
using System.Numerics;

namespace Stilargo.Core.Garrison
{
    /// <summary>Which ground points a garrison slot can shoot at: a window only those in front of its wall, a roof all of them.</summary>
    public sealed class FireArc
    {
        private const float DegreesToRadians = MathF.PI / 180f;
        private const float Half = 0.5f;
        private const float MinOffsetMetres = 0.0001f;

        private readonly float _halfArcCosine;

        public FireArc(GarrisonCombatSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            _halfArcCosine = MathF.Cos(settings.WindowFireArcDegrees * Half * DegreesToRadians);
        }

        public bool Covers(GarrisonSlot slot, Vector3 point)
        {
            if (slot == null)
            {
                throw new ArgumentNullException(nameof(slot));
            }

            if (slot.Kind == GarrisonSlotKind.Roof)
            {
                return true;
            }

            var offset = new Vector2(point.X - slot.Position.X, point.Z - slot.Position.Z);
            float length = offset.Length();
            if (length < MinOffsetMetres)
            {
                return true;
            }

            var facing = new Vector2(slot.Facing.X, slot.Facing.Z);
            return Vector2.Dot(offset / length, Vector2.Normalize(facing)) >= _halfArcCosine;
        }
    }
}
