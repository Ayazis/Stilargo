namespace Stilargo.Core.Boats
{
    /// <summary>One seat of the rowing boat, seen in the direction it is rowed in: positive is towards the bow.</summary>
    public readonly struct BoatSeat
    {
        // Feet stand clear of the seat before someone sits down on it.
        private const float StandingRoomMetres = 0.42f;

        private BoatSeat(int place, int facing)
        {
            AlongMetres = place * BoatGangway.SeatSpacingMetres;
            Facing = facing;
        }

        /// <summary>The rower looks back, as everyone who rows.</summary>
        public static BoatSeat Rower { get; } = new BoatSeat(0, -1);

        public static BoatSeat Bow { get; } = new BoatSeat(1, -1);

        public static BoatSeat Stern { get; } = new BoatSeat(-1, 1);

        public float AlongMetres { get; }

        /// <summary>1 for someone looking ahead, -1 for someone looking back.</summary>
        public int Facing { get; }

        public bool IsRower => AlongMetres == 0f;

        /// <summary>Where someone stands just before sitting down and just after getting up.</summary>
        public float StandingMetres => AlongMetres + (Facing * StandingRoomMetres);
    }
}
