using System;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// The leaf in one doorway. People open and close it; mutants can't, but they can bash a shut door until it
    /// breaks. An outside door can also be barricaded, which takes the blows first.
    /// </summary>
    public sealed class Door
    {
        private readonly DoorSettings _settings;

        public Door(WallPiece doorway, int floor, DoorSpot spot, DoorSettings settings)
        {
            Doorway = doorway ?? throw new ArgumentNullException(nameof(doorway));
            if (doorway.Kind != WallPieceKind.Door)
            {
                throw new ArgumentException("A door hangs only in a doorway.", nameof(doorway));
            }

            Floor = floor >= 0 ? floor : throw new ArgumentOutOfRangeException(nameof(floor), floor, "Must not be negative.");
            Spot = spot;
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Health = settings.DoorHitPoints;
        }

        /// <summary>Raised whenever the state, the barricade or the health changes.</summary>
        public event Action Changed;

        public event Action<Door, DoorHappening> Happened;

        public WallPiece Doorway { get; }

        public int Floor { get; }

        public DoorSpot Spot { get; }

        public bool IsOutside => Doorway.IsExterior;

        public DoorState State { get; private set; } = DoorState.Open;

        public float Health { get; private set; }

        public float BarricadeHealth { get; private set; }

        public bool IsBarricaded => BarricadeHealth > 0f;

        public float BarricadeFraction => BarricadeHealth / _settings.BarricadeHitPoints;

        public float HealthFraction => Health / _settings.DoorHitPoints;

        /// <summary>Whether the door is shut because someone slammed it.</summary>
        public bool WasSlammed { get; private set; }

        /// <summary>Only a shut door stops people and sight; an open or broken one lets both through.</summary>
        public bool IsShut => State == DoorState.Closed;

        /// <summary>A barricade that mutants can't break keeps the door and everything behind it safe.</summary>
        public bool IsImpenetrable => IsBarricaded && !_settings.BarricadesCanBreak;

        public bool CanOpen => IsShut && !IsBarricaded;

        public bool CanClose => State == DoorState.Open;

        public bool CanBarricade => IsOutside && IsShut && !IsBarricaded;

        public bool TryOpen()
        {
            return CanOpen && SetState(DoorState.Open, DoorHappening.Opened);
        }

        public bool TryClose()
        {
            return CanClose && SetState(DoorState.Closed, DoorHappening.Closed);
        }

        /// <summary>Shuts the door hard: fast and loud.</summary>
        public bool TrySlam()
        {
            return CanClose && SetState(DoorState.Closed, DoorHappening.Slammed);
        }

        public void Barricade()
        {
            if (!CanBarricade)
            {
                throw new InvalidOperationException("Only a shut, unbarricaded outside door can be barricaded.");
            }

            BarricadeHealth = _settings.BarricadeHitPoints;
            Changed?.Invoke();
            Happened?.Invoke(this, DoorHappening.Barricaded);
        }

        /// <summary>Takes the barricade down and returns the planks that are still whole: all of them only if it was never hit.</summary>
        public int TearDownBarricade()
        {
            if (!IsBarricaded)
            {
                throw new InvalidOperationException("There is no barricade to tear down.");
            }

            int planks = (int)Math.Floor(_settings.PlanksPerBarricade * BarricadeFraction);
            BarricadeHealth = 0f;
            Changed?.Invoke();
            Happened?.Invoke(this, DoorHappening.BarricadeTornDown);
            return planks;
        }

        /// <summary>Blows land on the barricade first, then on the door; at no health left the door breaks.</summary>
        public void Bash(float damage)
        {
            if (!(damage >= 0f) || float.IsInfinity(damage))
            {
                throw new ArgumentOutOfRangeException(nameof(damage), damage, "Must be zero or positive.");
            }

            if (!IsShut || damage == 0f || IsImpenetrable)
            {
                return;
            }

            bool wasBarricaded = IsBarricaded;
            float onBarricade = Math.Min(BarricadeHealth, damage);
            BarricadeHealth -= onBarricade;
            Health = Math.Max(0f, Health - (damage - onBarricade));
            if (Health <= 0f)
            {
                SetState(DoorState.Broken, DoorHappening.Broke);
                return;
            }

            Changed?.Invoke();
            if (wasBarricaded && !IsBarricaded)
            {
                Happened?.Invoke(this, DoorHappening.BarricadeBattered);
            }
        }

        private bool SetState(DoorState state, DoorHappening happening)
        {
            State = state;
            WasSlammed = happening == DoorHappening.Slammed;
            Changed?.Invoke();
            Happened?.Invoke(this, happening);
            return true;
        }
    }
}
