using System;
using System.Numerics;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Interiors.BreakIns
{
    /// <summary>
    /// A ground-floor window in an outside wall. It stops mutants until they have bashed the frame out; planks nailed up
    /// from inside take the blows first, also over a window that is already broken. Sight passes through either way.
    /// </summary>
    public sealed class HouseWindow : IWayIn, IBarricadable
    {
        private readonly WindowSettings _settings;
        private readonly Barricade _barricade;

        /// <param name="opening">The stretch of outside wall the window is in.</param>
        /// <param name="spot">Its middle at floor level, with the direction out of the house.</param>
        /// <param name="settings">How much the window and its planks take.</param>
        /// <param name="doors">What planks cost and whether they can break, as for doors.</param>
        public HouseWindow(WallPiece opening, DoorSpot spot, WindowSettings settings, DoorSettings doors)
        {
            Opening = opening ?? throw new ArgumentNullException(nameof(opening));
            if (opening.Kind != WallPieceKind.Window || !opening.IsExterior)
            {
                throw new ArgumentException("Only a window in an outside wall is a way in.", nameof(opening));
            }

            Spot = spot;
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _barricade = new Barricade(settings.BarricadeHitPoints, doors);
            Health = settings.HitPoints;
        }

        /// <summary>Raised whenever the planks or the health change.</summary>
        public event Action Changed;

        public event Action<HouseWindow, DoorHappening> Happened;

        public WallPiece Opening { get; }

        public DoorSpot Spot { get; }

        /// <summary>Only ground-floor windows can be climbed through.</summary>
        public int Floor => 0;

        public float Health { get; private set; }

        public float HealthFraction => Health / _settings.HitPoints;

        public bool IsBroken => Health <= 0f;

        public bool IsBarricaded => _barricade.IsUp;

        public float BarricadeFraction => _barricade.Fraction;

        public bool IsImpenetrable => _barricade.IsImpenetrable;

        public bool KeepsMutantsOut => IsBarricaded || !IsBroken;

        /// <summary>True while a mutant is on its way over the sill.</summary>
        public bool IsClimbed { get; set; }

        public bool CanBarricade => !IsBarricaded && !IsClimbed;

        public bool CanWorkFrom(Vector3 point)
        {
            return Spot.SideOf(point) < 0f;
        }

        public Vector3 StandPoint(Vector3 point, float distanceMetres)
        {
            return Spot.Centre - (Spot.Across * distanceMetres);
        }

        public void Barricade()
        {
            if (!CanBarricade)
            {
                throw new InvalidOperationException("Only an unbarricaded window that nobody is climbing through can be barricaded.");
            }

            _barricade.PutUp();
            Changed?.Invoke();
            Happened?.Invoke(this, DoorHappening.Barricaded);
        }

        public int TearDownBarricade()
        {
            int planks = _barricade.TakeDown();
            Changed?.Invoke();
            Happened?.Invoke(this, DoorHappening.BarricadeTornDown);
            return planks;
        }

        public void Bash(float damage)
        {
            bool wasBarricaded = IsBarricaded;
            bool wasBroken = IsBroken;
            float past = _barricade.Absorb(damage);
            Health = Math.Max(0f, Health - past);
            Changed?.Invoke();
            if (IsBroken && !wasBroken)
            {
                Happened?.Invoke(this, DoorHappening.Broke);
            }
            else if (wasBarricaded && !IsBarricaded)
            {
                Happened?.Invoke(this, DoorHappening.BarricadeBattered);
            }
        }
    }
}
