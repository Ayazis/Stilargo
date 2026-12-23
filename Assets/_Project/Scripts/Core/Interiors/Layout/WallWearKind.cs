namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>What a hundred years left of one wall model. The facade is bare brick in all of them.</summary>
    public enum WallWearKind
    {
        /// <summary>A sheet of plaster runs on across both ends.</summary>
        Held,

        /// <summary>A sheet runs on across one end; the other end is bare brick.</summary>
        Edge,

        /// <summary>A sheet of its own, with bare brick at both ends.</summary>
        Island,

        /// <summary>Brick, with scraps of plaster at most.</summary>
        Bare,

        /// <summary>Bare at both ends, with a hole right through that people can see through but not pass.</summary>
        Holed,

        /// <summary>As <see cref="Held"/>, with a hole; inner walls only.</summary>
        HeldHoled,

        /// <summary>As <see cref="Edge"/>, with a hole; inner walls only.</summary>
        EdgeHoled,

        /// <summary>Bare, and its top has crumbled away under the open sky.</summary>
        Ruined
    }
}
