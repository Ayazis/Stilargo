using UnityEngine;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.City;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>Where one wall model goes on a box of wall, in the box's own space (one unit is the box's whole size).</summary>
    public readonly struct WallModule
    {
        private const float Half = 0.5f;
        private const float CellMetres = 0.5f;
        private const float PatternStepsPerMetre = 10f;
        private const int PatternCount = 997;

        private readonly float _boxDepthMetres;
        private readonly int _wallCells;

        public WallModule(WallStretch stretch, WallWearPlan wear, (int Offset, int Length) cells)
        {
            Transform box = stretch.Box.transform;
            Vector3 size = box.localScale;
            bool isAlongX = stretch.Piece.Line.Axis == WallAxis.AlongX;
            Vector3 along = isAlongX ? Vector3.right : Vector3.forward;
            _wallCells = stretch.Piece.Line.Length;
            _boxDepthMetres = isAlongX ? size.z : size.x;
            Cells = cells.Length;
            Rotation = FacingRotation.Of(stretch.Front);
            Foot = (along * (((cells.Offset + (cells.Length * Half)) / _wallCells) - Half)) - (Vector3.up * Half);
            Stretch = (isAlongX ? size.x : size.z) / (_wallCells * CellMetres);
            Pattern = PatternAt(box.TransformPoint(Foot));
            Wear = wear.Of(stretch.Floor, stretch.Piece, stretch.Piece.Line.Part(cells.Offset, cells.Length));
        }

        public int Cells { get; }

        /// <summary>A number that stays the same for the same place, to pick variants with.</summary>
        public int Pattern { get; }

        public WallWear Wear { get; }

        public Vector3 Foot { get; }

        public Quaternion Rotation { get; }

        /// <summary>How much longer than its true size the model stands: 1, or a little more where the wall closes a house corner.</summary>
        public float Stretch { get; }

        /// <summary>Surfaces are projected in world space, so mirroring a model doesn't mirror its paint or brick.</summary>
        public (Vector3 Position, Quaternion Rotation, Vector3 Scale) Pose(float modelHeightMetres)
        {
            float length = 1f / (_wallCells * CellMetres);
            return (Foot, Rotation, new Vector3(Wear.IsMirrored ? -length : length, 1f / modelHeightMetres, 1f / _boxDepthMetres));
        }

        public static int PatternAt(Vector3 point)
        {
            return Mathf.Abs(Vector3Int.RoundToInt(point * PatternStepsPerMetre).GetHashCode() % PatternCount);
        }
    }
}
