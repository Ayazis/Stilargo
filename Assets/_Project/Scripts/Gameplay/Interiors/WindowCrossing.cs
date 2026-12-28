using System;
using System.Collections.Generic;
using Stilargo.Core.Boats;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// The way over one window's sill. For mutants it is open while nothing keeps them out, for a soldier only while that
    /// soldier's way leads through it. Each has a NavMesh area of its own, which
    /// the other leaves out of its walking mask. One climbs at a time; the others wait in front.
    /// </summary>
    public sealed class WindowCrossing : MonoBehaviour, IOffMeshCrossing, IWindowPassage
    {
        // The first areas Unity leaves free. Nothing is baked in them, so they only ever hold these links.
        private const int MutantArea = 3;
        private const int SoldierArea = 4;
        public const int MutantAreaMask = 1 << MutantArea;
        public const int SoldierAreaMask = 1 << SoldierArea;

        private readonly List<(NavMeshAgent Agent, WindowClimb Climb, Action Arrive)> _climbers = new List<(NavMeshAgent, WindowClimb, Action)>();
        private readonly List<Func<bool>> _expected = new List<Func<bool>>();
        private HouseWindow _window;
        private StartHouse _house;
        private (Vector3 Outside, Vector3 Inside) _landings;
        private float _sillMetres;
        private float _climbSeconds;
        private int _agentType;
        private NavMeshLinkInstance _mutantLink;
        private NavMeshLinkInstance _soldierLink;

        /// <param name="landings">The points on the NavMesh in front of and behind the window.</param>
        /// <param name="climb">How high the sill is and how long climbing over it takes.</param>
        public void Construct(HouseWindow window, (Vector3 Outside, Vector3 Inside) landings, (float SillMetres, float Seconds) climb, int agentType)
        {
            if (_window != null)
            {
                throw new InvalidOperationException($"{name} already leads through a window.");
            }

            _window = window ?? throw new ArgumentNullException(nameof(window));
            _landings = landings;
            _sillMetres = climb.SillMetres;
            _climbSeconds = climb.Seconds;
            _agentType = agentType;
            _window.Changed += OpenOrClose;
            OpenOrClose();
        }

        /// <param name="house">The house the window belongs to.</param>
        public void LeadInto(StartHouse house)
        {
            _house = house ?? throw new ArgumentNullException(nameof(house));
        }

        public bool IsInside(System.Numerics.Vector3 point)
        {
            return _house.Frame.Contains(point.ToUnity());
        }

        public System.Numerics.Vector3 Landing(bool isInside)
        {
            return (isInside ? _landings.Inside : _landings.Outside).ToNumerics();
        }

        public void OpenFor(Func<bool> isComing)
        {
            _expected.Add(isComing ?? throw new ArgumentNullException(nameof(isComing)));
            if (!NavMesh.IsLinkValid(_soldierLink))
            {
                _soldierLink = Link(SoldierArea);
            }
        }

        public float? ClimbProgress(NavMeshAgent agent)
        {
            return _climbers.Count > 0 && _climbers[0].Agent == agent ? _climbers[0].Climb.Progress : (float?)null;
        }

        public RiderMotion? RideOf(NavMeshAgent agent)
        {
            return null;
        }

        public void Carry(NavMeshAgent agent, Action arrive)
        {
            if (_climbers.Exists(climber => climber.Agent == agent))
            {
                return;
            }

            bool isOutside = (agent.transform.position - _landings.Outside).sqrMagnitude < (agent.transform.position - _landings.Inside).sqrMagnitude;
            Vector3 from = isOutside ? _landings.Outside : _landings.Inside;
            Vector3 to = isOutside ? _landings.Inside : _landings.Outside;
            _climbers.Add((agent, new WindowClimb(from.ToNumerics(), to.ToNumerics(), _sillMetres, _climbSeconds), arrive));
            _window.IsClimbed = true;
        }

        // A climb is short; a new order waits until it is over.
        public bool CanTurnBack(NavMeshAgent agent, System.Numerics.Vector3? destination)
        {
            return false;
        }

        public void PutDown(NavMeshAgent agent)
        {
            Vector3 position = agent.transform.position;
            bool isOutside = (position - _landings.Outside).sqrMagnitude < (position - _landings.Inside).sqrMagnitude;
            Vector3 landing = isOutside ? _landings.Outside : _landings.Inside;
            Forget(agent);
            agent.updatePosition = true;
            if (!agent.Warp(landing))
            {
                throw new InvalidOperationException($"Could not put {agent.name} down at {landing}.");
            }
        }

        private void LateUpdate()
        {
            _climbers.RemoveAll(climber => climber.Agent == null || !climber.Agent.enabled || !climber.Agent.isOnOffMeshLink);
            if (_climbers.Count > 0)
            {
                Move(_climbers[0]);
            }

            if (_window != null)
            {
                _window.IsClimbed = _climbers.Count > 0;
                CloseBehindSoldiers();
            }
        }

        private void Move((NavMeshAgent Agent, WindowClimb Climb, Action Arrive) climber)
        {
            climber.Climb.Tick(Time.deltaTime);
            NavMeshAgent agent = climber.Agent;
            if (climber.Climb.IsDone)
            {
                Forget(agent);
                climber.Arrive();
                agent.updatePosition = true;
                return;
            }

            // Keeps the body on the sill between frames, so vision and combat see where it really is.
            agent.updatePosition = false;
            agent.transform.SetPositionAndRotation(
                climber.Climb.Feet.ToUnity() + (Vector3.up * agent.baseOffset),
                Quaternion.LookRotation(Vector3.ProjectOnPlane(climber.Climb.Direction.ToUnity(), Vector3.up)));
        }

        private void Forget(NavMeshAgent agent)
        {
            _climbers.RemoveAll(climber => climber.Agent == agent);
        }

        private void CloseBehindSoldiers()
        {
            _expected.RemoveAll(isComing => !isComing());
            bool isNeeded = _climbers.Count > 0 || (_expected.Count > 0 && !_window.IsBarricaded);
            if (!isNeeded)
            {
                Close(ref _soldierLink);
            }
        }

        private void OpenOrClose()
        {
            bool isOpen = NavMesh.IsLinkValid(_mutantLink);
            if (isOpen && _window.KeepsMutantsOut)
            {
                Close(ref _mutantLink);
            }
            else if (!isOpen && !_window.KeepsMutantsOut)
            {
                _mutantLink = Link(MutantArea);
            }
        }

        private NavMeshLinkInstance Link(int area)
        {
            NavMeshLinkInstance link = NavMesh.AddLink(new NavMeshLinkData
            {
                agentTypeID = _agentType,
                area = area,
                bidirectional = true,
                startPosition = _landings.Outside,
                endPosition = _landings.Inside,
            });
            if (!NavMesh.IsLinkValid(link))
            {
                throw new InvalidOperationException($"Could not open the way through the window at {_landings.Outside}.");
            }

            NavMesh.SetLinkOwner(link, this);
            return link;
        }

        private static void Close(ref NavMeshLinkInstance link)
        {
            if (NavMesh.IsLinkValid(link))
            {
                NavMesh.RemoveLink(link);
                link = default;
            }
        }

        private void OnDestroy()
        {
            if (_window != null)
            {
                _window.Changed -= OpenOrClose;
            }

            Close(ref _mutantLink);
            Close(ref _soldierLink);
        }
    }
}
