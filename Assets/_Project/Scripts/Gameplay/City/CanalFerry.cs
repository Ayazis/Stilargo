using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City.CanalTown;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.City
{
    /// <summary>A moving rowing boat and its fixed bidirectional path between the two quays.</summary>
    public sealed class CanalFerry : MonoBehaviour
    {
        // Jump is the built-in off-mesh area. Mutants exclude it from their walking mask.
        private const int LinkArea = 2;
        public const int AreaMask = 1 << LinkArea;
        private const float QuayInsetMetres = 1.8f;
        private const float LandingRadiusMetres = 1f;
        private const float MooringOffsetMetres = 3.2f;
        private const float SeatHeightMetres = 0.25f;
        private const float SeatSpacingMetres = 1f;
        private const float BoardingShare = 0.15f;
        private const float Half = 0.5f;

        private readonly Dictionary<NavMeshAgent, Action> _arrivals = new Dictionary<NavMeshAgent, Action>();
        private Ferry<NavMeshAgent> _ferry;
        private NavMeshLinkInstance _link;
        private Vector3 _north;
        private Vector3 _south;
        private Vector3 _northMooring;
        private Vector3 _southMooring;

        public void Connect(FerrySettings settings, int agentType, (float South, float North) banks)
        {
            _ferry = new Ferry<NavMeshAgent>(settings);
            _north = QuayAt(banks.North + QuayInsetMetres);
            _south = QuayAt(banks.South - QuayInsetMetres);
            _northMooring = WaterAt(banks.North - MooringOffsetMetres);
            _southMooring = WaterAt(banks.South + MooringOffsetMetres);
            transform.position = _northMooring;
            _link = NavMesh.AddLink(new NavMeshLinkData
            {
                agentTypeID = agentType,
                area = LinkArea,
                bidirectional = true,
                startPosition = _north,
                endPosition = _south,
            });
            if (!NavMesh.IsLinkValid(_link))
            {
                throw new InvalidOperationException($"Could not link the ferry landings at {_north} and {_south}.");
            }

            NavMesh.SetLinkOwner(_link, this);
        }

        public void WaitForBoat(NavMeshAgent agent, Action disembark)
        {
            if (_arrivals.ContainsKey(agent))
            {
                return;
            }

            _arrivals.Add(agent, disembark);
            _ferry.Join(agent, Origin(agent));
        }

        public bool Aboard(NavMeshAgent agent)
        {
            return _ferry.Passengers.Contains(agent);
        }

        public bool IsOnOriginBank(NavMeshAgent agent, float destinationZ)
        {
            return BankOf(destinationZ) == Origin(agent);
        }

        /// <summary>A cancelled waiter or a downed rider must stay reachable on dry land.</summary>
        public static void PutAshore(NavMeshAgent agent)
        {
            if (!(agent.currentOffMeshLinkData.owner is CanalFerry ferry))
            {
                return;
            }

            ferry._ferry.Remove(agent);
            ferry._arrivals.Remove(agent);
            Vector3 bank = ferry.BankOf(agent.transform.position.z) == CanalBank.North ? ferry._north : ferry._south;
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

            IReadOnlyList<NavMeshAgent> arrivals = _ferry.Tick(Time.deltaTime);
            foreach (NavMeshAgent rider in arrivals)
            {
                Action onArrival = _arrivals[rider];
                _arrivals.Remove(rider);
                if (rider != null && rider.enabled && rider.isOnOffMeshLink)
                {
                    onArrival();
                    rider.updatePosition = true;
                }
            }

            if (arrivals.Count > 0)
            {
                Debug.Log($"[Ferry] {arrivals.Count} arrived on the {_ferry.Departure} bank at x={transform.position.x:0}.");
            }

            if (_ferry.IsSailing)
            {
                MoveBoat();
            }
        }

        private void MoveBoat()
        {
            float progress = _ferry.Progress;
            float sailing = Mathf.InverseLerp(BoardingShare, 1f - BoardingShare, progress);
            float northToSouth = _ferry.Departure == CanalBank.North ? sailing : 1f - sailing;
            transform.position = Vector3.Lerp(_northMooring, _southMooring, Mathf.SmoothStep(0f, 1f, northToSouth));
            for (int index = 0; index < _ferry.Passengers.Count; index++)
            {
                NavMeshAgent rider = _ferry.Passengers[index];
                if (rider != null && rider.enabled && rider.isOnOffMeshLink)
                {
                    MoveRider(rider, index);
                }
            }
        }

        private void MoveRider(NavMeshAgent rider, int index)
        {
            // Keep the transform on the boat between frames so vision and combat see its current position.
            rider.updatePosition = false;
            float offset = (index - (_ferry.Passengers.Count - 1) * Half) * SeatSpacingMetres;
            Vector3 seat = transform.position + Vector3.forward * offset + Vector3.up * SeatHeightMetres;
            bool fromNorth = _ferry.Departure == CanalBank.North;
            float aboard = Mathf.Clamp01(_ferry.Progress / BoardingShare);
            float ashore = Mathf.Clamp01((1f - _ferry.Progress) / BoardingShare);
            Vector3 foot = Vector3.Lerp(fromNorth ? _north : _south, seat, aboard);
            foot = Vector3.Lerp(fromNorth ? _south : _north, foot, ashore);
            rider.transform.position = foot + Vector3.up * rider.baseOffset;
        }

        private CanalBank Origin(NavMeshAgent agent)
        {
            return BankOf(agent.transform.position.z);
        }

        private CanalBank BankOf(float z)
        {
            return z > (_north.z + _south.z) * Half ? CanalBank.North : CanalBank.South;
        }

        private Vector3 QuayAt(float z)
        {
            var landing = new Vector3(transform.position.x, 0f, z);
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
            if (NavMesh.IsLinkValid(_link))
            {
                NavMesh.RemoveLink(_link);
                _link = default;
            }
        }
    }
}
