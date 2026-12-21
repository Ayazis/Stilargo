using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Capture
{
    /// <summary>A single opening in the current room. A key stays with its lock for the whole squad.</summary>
    public sealed class SearchContainer
    {
        private const float ReachMetres = 1.25f;
        private readonly StartHouseSettings _settings;
        private readonly Vector2 _halfSize;

        internal SearchContainer(FurniturePiece piece, Vector3 centre, StartHouseSettings settings)
        {
            _settings = settings;
            Centre = centre;
            Piece = piece;
            IsPack = piece == null;
            IsCupboard = piece != null && piece.Height == FurnitureHeight.Tall;
            if (piece != null)
            {
                _halfSize = new Vector2(piece.Area.Width, piece.Area.Height) * (settings.CellMetres / 2f);
            }
        }

        public Vector3 Centre { get; }

        /// <summary>The furniture it opens; null for a pack on the floor.</summary>
        public FurniturePiece Piece { get; }
        public Vector3 Approach { get; internal set; }
        public bool IsPack { get; }

        /// <summary>Loose planks for barricading, lying on the floor instead of in furniture.</summary>
        public bool IsWoodPile { get; internal set; }
        public bool IsCupboard { get; }
        public bool IsOpen { get; internal set; }
        public bool IsLocked { get; internal set; }
        public bool IsUnlockedByKey { get; internal set; }
        public bool FoundKey { get; internal set; }
        public bool FoundRifle { get; internal set; }
        public int MoneyFound { get; internal set; }
        public ContainerSupplies Supplies { get; } = new ContainerSupplies();
        public bool IsEmpty => IsOpen && !Supplies.HasRemaining;
        public float NoiseMetres => IsLocked ? _settings.ForcedNoise
            : IsCupboard ? _settings.CupboardNoise : _settings.DrawerNoise;

        internal OpeningKind Opening => IsLocked ? OpeningKind.Forced
            : IsUnlockedByKey ? OpeningKind.KeyUnlock
            : IsPack ? OpeningKind.Pack
            : IsCupboard ? OpeningKind.Cupboard : OpeningKind.Drawer;

        public bool InReach(Vector3 position)
        {
            Vector3 offset = position - Centre;
            var outside = Vector2.Abs(new Vector2(offset.X, offset.Z)) - _halfSize;
            return Vector2.Max(Vector2.Zero, outside).LengthSquared() <= ReachMetres * ReachMetres;
        }
    }
}
