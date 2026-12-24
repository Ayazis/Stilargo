using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Combat;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.Interiors;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>
    /// Picks the post of a house guard: a random room of one floor other than the start room, where the
    /// soldiers arrive. The route names the room, so the house can stock it.
    /// </summary>
    public sealed class HousePatrols
    {
        private const float SampleRadiusMetres = 0.6f;

        private readonly StartHouse _house;
        private readonly float _length;
        private readonly IRandomSource _random;

        public HousePatrols(StartHouse house, float length, IRandomSource random)
        {
            _house = house ?? throw new ArgumentNullException(nameof(house));
            _length = length;
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>Where the soldiers arrive: the middle of the start room's floor.</summary>
        public Vector3 ArrivalPoint
        {
            get
            {
                Vector3 sum = Vector3.zero;
                var points = _house.StartPoints();
                foreach (Vector3 point in points)
                {
                    sum += point;
                }

                return sum / points.Count;
            }
        }

        /// <summary>The direction a guard standing at <paramref name="home"/> looks to have its back to the arrival point.</summary>
        public Quaternion FacingAwayFromArrival(Vector3 home)
        {
            Vector3 away = Vector3.ProjectOnPlane(home - ArrivalPoint, Vector3.up);
            return away.sqrMagnitude > 0f ? Quaternion.LookRotation(away.normalized) : Quaternion.identity;
        }

        /// <summary>A random room's patrol on the ground floor, or false when no other room there has a spot to stand.</summary>
        public bool TryChooseRoute(out (Vector3 home, Vector3 post, int floor, int room) route)
        {
            return TryChooseRoute(_house.Layout.Ground, out route);
        }

        /// <summary>The patrol of one room of <paramref name="floor"/>, counted from 0; false when it has no spot to stand.</summary>
        public bool TryRouteIn(FloorLayout floor, int roomIndex, out (Vector3 home, Vector3 post, int floor, int room) route)
        {
            if (roomIndex < 0 || roomIndex >= floor.Rooms.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(roomIndex), roomIndex, $"Floor {floor.Index} has {floor.Rooms.Count} rooms.");
            }

            return TryFindRoomPatrol(floor, floor.Rooms[roomIndex], roomIndex, out route);
        }

        /// <summary>A random room's patrol on <paramref name="ground"/>, or false when no room there has a spot to stand.</summary>
        public bool TryChooseRoute(FloorLayout ground, out (Vector3 home, Vector3 post, int floor, int room) route)
        {
            var routes = new List<(Vector3 home, Vector3 post, int floor, int room)>();
            for (int roomIndex = 0; roomIndex < ground.Rooms.Count; roomIndex++)
            {
                LayoutRoom room = ground.Rooms[roomIndex];
                if (room != _house.Layout.StartRoom && TryFindRoomPatrol(ground, room, roomIndex, out var found))
                {
                    routes.Add(found);
                }
            }

            if (routes.Count == 0)
            {
                route = default;
                return false;
            }

            route = routes[Mathf.Min(routes.Count - 1, (int)(_random.NextFloat() * routes.Count))];
            return true;
        }

        private bool TryFindRoomPatrol(FloorLayout floor, LayoutRoom room, int roomIndex, out (Vector3 home, Vector3 post, int floor, int room) route)
        {
            StartHouseFrame frame = _house.Frame;
            var candidates = floor.FreeCells(room).Select(cell => frame.CellCentre(cell, floor.Index)).ToList();
            foreach (Vector3 point in candidates)
            {
                if (TryStand(point, out Vector3 home))
                {
                    route = (home, NextPost(home, candidates), floor.Index, roomIndex);
                    return true;
                }
            }

            route = default;
            return false;
        }

        private Vector3 NextPost(Vector3 home, IEnumerable<Vector3> candidates)
        {
            // The post lies deeper in the house than home, so the guard walks and pauses with its back to the door.
            float homeDistance = Vector3.Distance(home, ArrivalPoint);
            var deeper = candidates.Where(p => Vector3.Distance(p, ArrivalPoint) > homeDistance).ToList();
            IEnumerable<Vector3> options = deeper.Count > 0 ? deeper : candidates;
            foreach (Vector3 point in options.OrderBy(p => Mathf.Abs(Vector3.Distance(p, home) - _length)))
            {
                if (TryStand(point, out Vector3 post))
                {
                    return post;
                }
            }

            return home;
        }

        private static bool TryStand(Vector3 point, out Vector3 result)
        {
            bool found = NavMesh.SamplePosition(point, out NavMeshHit hit, SampleRadiusMetres, NavMesh.AllAreas);
            result = hit.position;
            return found;
        }
    }
}
