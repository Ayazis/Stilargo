using System;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Dressing
{
    /// <summary>A prop placed in a room: the cells it takes up, and its exact middle on the floor.</summary>
    public sealed class DressingPiece
    {
        public DressingPiece(PropSpec prop, int floor, GridRect area)
        {
            Prop = prop ?? throw new ArgumentNullException(nameof(prop));
            Floor = floor;
            Area = area;
        }

        public PropSpec Prop { get; }

        public int Floor { get; }

        public GridRect Area { get; }

        /// <summary>Metres east of the house's south-west corner.</summary>
        public float EastMetres { get; private set; }

        /// <summary>Metres north of the house's south-west corner.</summary>
        public float NorthMetres { get; private set; }

        /// <summary>The way its front looks: into the room.</summary>
        public Facing Front { get; private set; }

        public DressingPiece StandingAt(float eastMetres, float northMetres, Facing front)
        {
            EastMetres = eastMetres;
            NorthMetres = northMetres;
            Front = front;
            return this;
        }
    }
}
