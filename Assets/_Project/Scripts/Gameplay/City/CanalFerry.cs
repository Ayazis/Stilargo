using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Boats;
using Stilargo.Core.City.CanalTown;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// A moving rowing boat and its fixed bidirectional path between the two quays. The path is always there, or with
    /// <see cref="FerrySettings.IsOnRequest"/> only while someone who asked for the boat is under way.
    /// </summary>
    public sealed class CanalFerry : MonoBehaviour, IOffMeshCrossing, IBoat
    {
        // Jump is the built-in off-mesh area. Mutants exclude it from their walking mask.
        private const int LinkArea = 2;
        public const int AreaMask = 1 << LinkArea;
        private const float LandingRadiusMetres = 1f;
        private const float Half = 0.5f;

        // Someone who can't get to the boat doesn't keep the others waiting longer than this.
        private const float LongestHoldSeconds = 4f;

        private readonly Dictionary<NavMeshAgent, Action> _arrivals = new Dictionary<NavMeshAgent, Action>();
        private readonly List<Func<bool>> _expected = new List<Func<bool>>();
        private Ferry<NavMeshAgent> _ferry;
        private BoatCrew _crew;
        private float _crossingSeconds;
        private int _agentType;
        private bool _isOnRequest;
        private readonly List<NavMeshLinkInstance> _links = new List<NavMeshLinkInstance>();
        private Vector3[] _north;
        private Vector3[] _south;
        private float _heldSeconds;
        private Vector3 _northMooring;
        private Vector3 _southMooring;

        public System.Numerics.Vector3 Place => transform.position.ToNumerics();

        public bool IsSailing => _ferry.IsSailing;

        public CanalBank Mooring => _ferry.Departure;

        public System.Numerics.Vector3 Landing(CanalBank bank)
        {
            return PlacesOn(bank)[0].ToNumerics();
        }

        public System.Numerics.Vector3 WaitingPlace(CanalBank bank, int number)
        {
            Vector3[] row = PlacesOn(bank);
            Vector3 inland = (bank == CanalBank.North ? Vector3.forward : Vector3.back) * BoatGangway.WaitingPlace(number).InlandMetres;
            return (row[number % row.Length] + inland).ToNumerics();
        }

        public CanalBank BankOf(System.Numerics.Vector3 point)
        {
            return BankOf(point.Z);
        }

        public void OpenFor(Func<bool> isComing)
        {
            _expected.Add(isComing ?? throw new ArgumentNullException(nameof(isComing)));
            OpenWay();
        }

        public void Connect(FerrySettings settings, int agentType, (float South, float North) banks)
        {
            _ferry = new Ferry<NavMeshAgent>(settings);
            _crossingSeconds = settings.CrossingSeconds;
            _north = FrontRowAt(banks.North + BoatGangway.LandingInsetMetres);
            _south = FrontRowAt(banks.South - BoatGangway.LandingInsetMetres);
            _northMooring = WaterAt(banks.North - BoatGangway.QuayMetres);
            _southMooring = WaterAt(banks.South + BoatGangway.QuayMetres);
            transform.position = _northMooring;
            _agentType = agentType;
            _isOnRequest = settings.IsOnRequest;
            if (!_isOnRequest)
            {
                OpenWay();
            }
        }

        private void OpenWay()
        {
            if (_links.Count > 0)
            {
                return;
            }

            // A way for each seat: with only one, those who get in together keep each other from its start.
            for (int place = 0; place < BoatTrip.MostRiders; place++)
            {
                _links.Add(LinkBetween(_north[place], _south[place]));
            }
        }

        private NavMeshLinkInstance LinkBetween(Vector3 north, Vector3 south)
        {
            NavMeshLinkInstance link = NavMesh.AddLink(new NavMeshLinkData
            {
                agentTypeID = _agentType,
                area = LinkArea,
                bidirectional = true,
                startPosition = north,
                endPosition = south,
            });
            if (!NavMesh.IsLinkValid(link))
            {
                throw new InvalidOperationException($"Could not link the ferry landings at {north} and {south}.");
            }

            NavMesh.SetLinkOwner(link, this);
            return link;
        }

        /// <summary>The agent waits on the quay until the boat takes it across.</summary>
        public void Carry(NavMeshAgent agent, Action arrive)
        {
            if (_arrivals.ContainsKey(agent))
            {
                return;
            }

            _arrivals.Add(agent, arrive);
            _ferry.Join(agent, Origin(agent));
        }

        /// <summary>Waiting passengers can turn back. Riders already on the water finish the trip first.</summary>
        public bool CanTurnBack(NavMeshAgent agent, System.Numerics.Vector3? destination)
        {
            return !_ferry.Passengers.Contains(agent) && (!destination.HasValue || BankOf(destination.Value.Z) == Origin(agent));
        }

        public float? ClimbProgress(NavMeshAgent agent)
        {
            return null;
        }

        public RiderMotion? RideOf(NavMeshAgent agent)
        {
            return _crew?.MotionOf(agent);
        }

        /// <summary>A cancelled waiter or a downed rider must stay reachable on dry land.</summary>
        public void PutDown(NavMeshAgent agent)
        {
            _ferry.Remove(agent);
            _arrivals.Remove(agent);
            _crew?.Leave(agent);
            Vector3 bank = PlacesOn(BankOf(agent.transform.position.z))[0];
            agent.updatePosition = true;
            if (!agent.Warp(bank))
            {
                throw new InvalidOperationException($"Could not put {agent.name} ashore at {bank}.");
            }
        }

        private void LateUpdate()
        {
            if (_ferry == null)
            {
                return;
            }

            IReadOnlyList<NavMeshAgent> arrivals = _ferry.Tick(IsHeldForOthers() ? 0f : Time.deltaTime);
            foreach (NavMeshAgent rider in arrivals)
            {
                Action onArrival = _arrivals[rider];
                _arrivals.Remove(rider);
                if (rider != null && rider.enabled && rider.isOnOffMeshLink)
                {
                    Release(rider, onArrival);
                }
            }

            if (arrivals.Count > 0)
            {
                Debug.Log($"[Ferry] {arrivals.Count} arrived on the {_ferry.Departure} bank at x={transform.position.x:0}.");
            }

            if (_ferry.IsSailing)
            {
                Sail();
            }
            else if (_crew != null)
            {
                _crew.GoAshore();
                _crew = null;
            }

            if (_isOnRequest)
            {
                CloseBehindRiders();
            }
        }

        // Those who go together don't all step up in the same moment, and the boat shouldn't leave with only the first.
        private bool IsHeldForOthers()
        {
            bool isSomeoneMissing = !_ferry.IsSailing && _arrivals.Count > 0 && _arrivals.Count < _expected.Count(isComing => isComing());
            _heldSeconds = isSomeoneMissing ? _heldSeconds + Time.deltaTime : 0f;
            return isSomeoneMissing && _heldSeconds <= LongestHoldSeconds;
        }

        // Left open, the way would take anyone sent to the other bank across.
        private void CloseBehindRiders()
        {
            _expected.RemoveAll(isComing => !isComing());
            if (_expected.Count == 0 && _arrivals.Count == 0)
            {
                Disconnect();
            }
        }

        private void Sail()
        {
            bool fromNorth = _ferry.Departure == CanalBank.North;
            if (_crew == null)
            {
                var heading = fromNorth ? Vector3.back : Vector3.forward;
                _crew = new BoatCrew(transform, heading, _ferry.Passengers, _crossingSeconds);
            }

            float seconds = _ferry.Progress * _crossingSeconds;
            Vector3 from = fromNorth ? _northMooring : _southMooring;
            Vector3 to = fromNorth ? _southMooring : _northMooring;
            Vector3 place = Vector3.Lerp(from, to, _crew.Trip.Sailed(seconds));

            // How high it lies is up to the waves.
            place.y = transform.position.y;
            transform.position = place;
            _crew.Move(seconds);
        }

        // Leaves the rider where they stand; several who got out together stand side by side.
        private static void Release(NavMeshAgent rider, Action onArrival)
        {
            Vector3 ashore = rider.transform.position;
            onArrival();
            Vector3 next = rider.nextPosition;
            rider.nextPosition = new Vector3(ashore.x, next.y, ashore.z);
            rider.updatePosition = true;
        }

        private CanalBank Origin(NavMeshAgent agent)
        {
            return BankOf(agent.transform.position.z);
        }

        private CanalBank BankOf(float z)
        {
            return z > (_north[0].z + _south[0].z) * Half ? CanalBank.North : CanalBank.South;
        }

        private Vector3[] PlacesOn(CanalBank bank)
        {
            return bank == CanalBank.North ? _north : _south;
        }

        private Vector3[] FrontRowAt(float z)
        {
            return Enumerable.Range(0, BoatTrip.MostRiders)
                .Select(number => QuayAt(transform.position.x + BoatGangway.WaitingPlace(number).AsideMetres, z))
                .ToArray();
        }

        private static Vector3 QuayAt(float x, float z)
        {
            var landing = new Vector3(x, 0f, z);
            if (NavMesh.SamplePosition(landing, out NavMeshHit hit, LandingRadiusMetres, NavMesh.AllAreas))
            {
                return hit.position;
            }

            throw new InvalidOperationException($"Ferry landing at {landing} is off the NavMesh.");
        }

        private Vector3 WaterAt(float z)
        {
            return new Vector3(transform.position.x, transform.position.y, z);
        }

        private void OnDestroy()
        {
            Disconnect();
        }

        public void Disconnect()
        {
            foreach (NavMeshLinkInstance link in _links.Where(NavMesh.IsLinkValid))
            {
                NavMesh.RemoveLink(link);
            }

            _links.Clear();
        }
    }
}
