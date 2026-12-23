using System;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>One built box of wall and what the shell must know to dress it: which wall it is and where it starts.</summary>
    public sealed class WallStretch
    {
        public WallStretch(GameObject box, WallPiece piece, FloorLayout floor)
        {
            Box = box != null ? box : throw new ArgumentNullException(nameof(box));
            Piece = piece ?? throw new ArgumentNullException(nameof(piece));
            Floor = floor ?? throw new ArgumentNullException(nameof(floor));
        }

        public GameObject Box { get; }

        public WallPiece Piece { get; }

        public FloorLayout Floor { get; }

        /// <summary>Height of the box's foot above the floor; above zero over an opening.</summary>
        public float BottomMetres { get; private set; }

        /// <summary>The cutaway of an outer wall; null for an inner one.</summary>
        public CutawayWall Cutaway { get; private set; }

        public bool IsGround => Floor.Index == 0;

        /// <summary>The way the models' front looks: out of the house, or north or east for an inner wall.</summary>
        public Facing Front => Piece.IsExterior ? Piece.Outward : Piece.Line.Axis == WallAxis.AlongX ? Facing.North : Facing.East;

        public WallStretch From(float bottomMetres)
        {
            BottomMetres = bottomMetres;
            return this;
        }

        public WallStretch CutBy(CutawayWall cutaway)
        {
            Cutaway = cutaway;
            return this;
        }

        /// <summary>The rooms the models' front and back look into; the front of an outer wall has none.</summary>
        public (LayoutRoom Front, LayoutRoom Back) RoomsOf(WallRun run)
        {
            return Piece.IsExterior ? (null, run.Before ?? run.Beyond) : (run.Beyond, run.Before);
        }
    }
}
