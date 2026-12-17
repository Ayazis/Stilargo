using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.Interiors;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>Finds walkable posts along the front wall and in a room away from the starting soldier.</summary>
    public sealed class HousePatrols
    {
        private const float SampleRadiusMetres = 0.6f;
        private const float FrontSetbackMetres = 2f;
        private readonly StartHouse _house;
        private readonly float _length;

        public HousePatrols(StartHouse house, float length)
        {
            _house = house ?? throw new ArgumentNullException(nameof(house));
            _length = length;
        }

        public IEnumerable<(Vector3 home, Vector3 post)> Routes()
        {
            StartHouseFrame frame = _house.Frame;
            WallLine entrance = _house.Layout.Entrance.Line;
            Vector3 door = Vector3.Lerp(frame.Corner(entrance.Start, 0), frame.Corner(entrance.End, 0), 0.5f);
            Vector3 street = door + Vector3.back * FrontSetbackMetres;
            if (TryStand(street, out Vector3 home) && TryStand(street + Vector3.right * _length, out Vector3 post))
            {
                yield return (home, post);
            }

            InteriorLayout layout = _house.Layout;
            Vector3 start = frame.AreaCentre(layout.StartRoom.Area, 0);
            foreach (FloorLayout floor in layout.Floors)
            {
                if (TryFindRoomPatrol(floor, start, out var route))
                {
                    yield return route;
                }
            }
        }

        private bool TryFindRoomPatrol(FloorLayout floor, Vector3 start, out (Vector3 home, Vector3 post) route)
        {
            StartHouseFrame frame = _house.Frame;
            var rooms = floor.Rooms.Where(room => room != _house.Layout.StartRoom)
                .OrderByDescending(room => Vector3.Distance(start, frame.AreaCentre(room.Area, floor.Index)));
            foreach (LayoutRoom room in rooms)
            {
                var candidates = floor.FreeCells(room).Select(cell => frame.CellCentre(cell, floor.Index));
                foreach (Vector3 point in candidates)
                {
                    if (TryStand(point, out Vector3 home))
                    {
                        route = (home, NextPost(home, candidates));
                        return true;
                    }
                }
            }

            route = default;
            return false;
        }

        private Vector3 NextPost(Vector3 home, IEnumerable<Vector3> candidates)
        {
            foreach (Vector3 point in candidates.OrderBy(p => Mathf.Abs(Vector3.Distance(p, home) - _length)))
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
