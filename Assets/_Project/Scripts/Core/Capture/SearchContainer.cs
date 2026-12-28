using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Capture
{
    /// <summary>A single opening in the current room. A key stays with its lock for the whole squad.</summary>
    public sealed class SearchContainer
    {
        private const float ReachMetres = 1.25f;
        private readonly StartHouseSettings _settings;
        private readonly Vector2 _halfSize;

        internal SearchContainer(FurniturePiece piece, Vector3 centre, StartHouseSettings settings, FurniturePiece liesOn = null)
        {
            _settings = settings;
            Centre = centre;
            Piece = piece;
            IsPack = piece == null;
            IsCupboard = piece != null && piece.Height == FurnitureHeight.Tall;
            LiesOn = liesOn;
            FurniturePiece footprint = piece ?? liesOn;
            if (footprint != null)
            {
                _halfSize = new Vector2(footprint.Area.Width, footprint.Area.Height) * (settings.CellMetres / 2f);
            }
        }

        public Vector3 Centre { get; }

        /// <summary>The furniture it opens; null for a pack on the floor.</summary>
        public FurniturePiece Piece { get; }

        /// <summary>The furniture a loose find lies on; null for one on the floor and for furniture itself.</summary>
        public FurniturePiece LiesOn { get; }

        /// <summary>Lies there for everyone to see, instead of inside something.</summary>
        public bool IsInPlainSight { get; internal set; }
        public Vector3 Approach { get; internal set; }
        public bool IsPack { get; }

        /// <summary>Loose planks for barricading, lying on the floor instead of in furniture.</summary>
        public bool IsWoodPile { get; internal set; }
        public bool IsCupboard { get; }
        public bool IsOpen { get; internal set; }
        public bool IsLocked { get; internal set; }
        public bool IsUnlockedByKey { get; internal set; }
        public bool FoundKey { get; internal set; }

        /// <summary>The lock in another room that the key in here fits; null without such a key.</summary>
        internal SearchContainer KeyTo { get; private set; }

        /// <summary>The locked door that the key in here fits; null without such a key.</summary>
        internal Door DoorKey { get; set; }

        /// <summary>Whether the key to something in another room lies in here.</summary>
        public bool HoldsKey => KeyTo != null || DoorKey != null;

        /// <summary>True when the key to this lock lies in another room.</summary>
        public bool IsKeyElsewhere { get; private set; }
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

        /// <summary>Locks <paramref name="other"/>, in another room, and puts its key in here.</summary>
        internal void HoldKeyTo(SearchContainer other)
        {
            KeyTo = other;
            other.IsLocked = true;
            other.IsKeyElsewhere = true;
        }

        /// <summary>Whoever opens this has the key in here, unless its lock was forced before.</summary>
        internal void HandOverKey()
        {
            if (DoorKey != null && DoorKey.IsLocked)
            {
                FoundKey = true;
                DoorKey.Unlock();
            }

            if (KeyTo == null || !KeyTo.IsLocked)
            {
                return;
            }

            FoundKey = true;
            KeyTo.IsLocked = false;
            KeyTo.IsUnlockedByKey = true;
        }

        /// <summary>A place in plain sight on top of this piece of furniture.</summary>
        internal SearchContainer OnTop()
        {
            return new SearchContainer(null, Centre, _settings, Piece) { Approach = Approach, IsInPlainSight = true };
        }

        public bool InReach(Vector3 position)
        {
            Vector3 offset = position - Centre;
            var outside = Vector2.Abs(new Vector2(offset.X, offset.Z)) - _halfSize;
            return Vector2.Max(Vector2.Zero, outside).LengthSquared() <= ReachMetres * ReachMetres;
        }
    }
}
