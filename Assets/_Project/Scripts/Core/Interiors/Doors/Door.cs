using System;
using System.Numerics;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// The leaf in one doorway. People open and close it; mutants can't, but they can bash a shut door until it
    /// breaks. An outside door can also be barricaded, which takes the blows first.
    /// </summary>
    public sealed class Door : IWayIn, IBarricadable
    {
        private readonly DoorSettings _settings;
        private readonly Barricade _barricade;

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
            _barricade = new Barricade(settings.BarricadeHitPoints, settings);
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

        public float BarricadeHealth => _barricade.Health;

        public bool IsBarricaded => _barricade.IsUp;

        public float BarricadeFraction => _barricade.Fraction;

        public float HealthFraction => Health / _settings.DoorHitPoints;

        /// <summary>Whether the door is shut because someone slammed it.</summary>
        public bool WasSlammed { get; private set; }

        /// <summary>Only a shut door stops people and sight; an open or broken one lets both through.</summary>
        public bool IsShut => State == DoorState.Closed;

        /// <summary>An open or broken door lets mutants through too.</summary>
        public bool KeepsMutantsOut => IsShut;

        /// <summary>A barricade that mutants can't break keeps the door and everything behind it safe.</summary>
        public bool IsImpenetrable => _barricade.IsImpenetrable;

        /// <summary>What the player calls the room behind it, for a door that has to be found; empty for any other.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>A locked door needs its key, or force.</summary>
        public bool IsLocked { get; private set; }

        public bool CanOpen => IsShut && !IsBarricaded && !IsLocked;

        public bool CanClose => State == DoorState.Open;

        public bool CanBarricade => IsOutside && IsShut && !IsBarricaded;

        /// <summary>Shuts the door and locks it, before anyone has come near it.</summary>
        public void Lock()
        {
            TryClose();
            if (!IsShut)
            {
                throw new InvalidOperationException("A broken door can't be locked.");
            }

            IsLocked = true;
            Changed?.Invoke();
        }

        /// <summary>Whoever has the key opens the door like any other from now on.</summary>
        public void Unlock()
        {
            IsLocked = false;
            Changed?.Invoke();
        }

        /// <summary>Breaks a locked door open; it never shuts again.</summary>
        public void ForceLock()
        {
            if (!IsLocked)
            {
                throw new InvalidOperationException("Only a locked door is forced.");
            }

            IsLocked = false;
            Health = 0f;
            SetState(DoorState.Broken, DoorHappening.Broke);
        }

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

        /// <summary>The planks can be nailed on from either side.</summary>
        public bool CanWorkFrom(Vector3 point)
        {
            return true;
        }

        public Vector3 StandPoint(Vector3 point, float distanceMetres)
        {
            return Spot.InFrontOn(point, distanceMetres);
        }

        public void Barricade()
        {
            if (!CanBarricade)
            {
                throw new InvalidOperationException("Only a shut, unbarricaded outside door can be barricaded.");
            }

            _barricade.PutUp();
            Changed?.Invoke();
            Happened?.Invoke(this, DoorHappening.Barricaded);
        }

        /// <summary>Takes the barricade down and returns the planks that are still whole: all of them only if it was never hit.</summary>
        public int TearDownBarricade()
        {
            int planks = _barricade.TakeDown();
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
            Health = Math.Max(0f, Health - _barricade.Absorb(damage));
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
