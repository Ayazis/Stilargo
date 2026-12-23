using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using Stilargo.Core.Combat;
using Stilargo.Core.Fog;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Opens the start house up for the camera while any of the player's living soldiers is inside: the roof and every floor above
    /// theirs are hidden, and the outer walls of their floor that face the camera are cut down to a low stub. With
    /// nobody inside the house is shown whole, unless a soldier peeks in from the street. Only redraws when the floor or the camera's side changes.
    /// </summary>
    public sealed class StartHouseCutaway : MonoBehaviour
    {
        private const int NobodyInside = -1;
        private const int SideCount = 4;

        private StartHouse _house;
        private float _cutawayWallMetres;
        private Transform _camera;
        private IReadOnlyList<ICombatTarget> _watched;
        private DoorPeeking _peeking;
        private StartHouseView _view = StartHouseView.AsPlayed;
        private int _shownFloor = int.MinValue;
        private int _shownSides = -1;

        private bool IsConstructed => _house != null;

        public void Construct(StartHouse house, StartHouseLook look, Transform camera)
        {
            _house = house ?? throw new ArgumentNullException(nameof(house));
            _cutawayWallMetres = (look ?? throw new ArgumentNullException(nameof(look))).CutawayWallMetres;
            _camera = camera != null ? camera : throw new ArgumentNullException(nameof(camera));
            _watched = Array.Empty<ICombatTarget>();
        }

        /// <summary>
        /// The soldiers whose floor is opened up: a live list (recruits join it), so every soldier counts. The lowest
        /// floor any of them is on wins.
        /// </summary>
        public void Watch(IReadOnlyList<ICombatTarget> soldiers)
        {
            _watched = soldiers ?? throw new ArgumentNullException(nameof(soldiers));
        }

        /// <summary>Also opens the house up for a soldier outside who peeks in, or the view would stay behind the walls.</summary>
        public void WatchPeeking(DoorPeeking peeking)
        {
            _peeking = peeking ?? throw new ArgumentNullException(nameof(peeking));
        }

        /// <summary>Keeps the house in one state for a photo tour, whoever stands in it.</summary>
        public void Pin(StartHouseView view)
        {
            _view = view;
        }

        private void LateUpdate()
        {
            if (!IsConstructed)
            {
                return;
            }

            int floor = PinnedFloor() ?? ViewedFloor();
            float yaw = _camera.eulerAngles.y;
            int sides = FacingSides(yaw);
            if (floor == _shownFloor && sides == _shownSides)
            {
                return;
            }

            _shownFloor = floor;
            _house.ViewedFloor = floor;
            _shownSides = sides;
            Apply(floor, yaw);
        }

        private int? PinnedFloor()
        {
            switch (_view)
            {
                case StartHouseView.Closed:
                    return NobodyInside;
                case StartHouseView.Ground:
                    return 0;
                case StartHouseView.Upper:
                    return _house.Parts.FloorCount - 1;
                default:
                    return null;
            }
        }

        private int ViewedFloor()
        {
            int lowest = IsPeekedInto() ? _peeking.Door.Floor : int.MaxValue;
            foreach (ICombatTarget soldier in _watched)
            {
                if (soldier == null || !soldier.IsAlive)
                {
                    continue;
                }

                var position = new Vector3(soldier.Position.X, soldier.Position.Y, soldier.Position.Z);
                if (_house.Frame.Contains(position))
                {
                    lowest = Math.Min(lowest, _house.Frame.FloorOf(position));
                }
            }

            return lowest == int.MaxValue ? NobodyInside : lowest;
        }

        private bool IsPeekedInto()
        {
            if (_peeking == null || !_peeking.IsPeeking)
            {
                return false;
            }

            WorldPoint eye = _peeking.View.Position;
            return _house.Frame.Contains(new Vector3(eye.X, eye.Y, eye.Z));
        }

        // A bit per compass side that faces the camera, to notice when the camera has turned enough to matter.
        private static int FacingSides(float yaw)
        {
            int sides = 0;
            for (int side = 0; side < SideCount; side++)
            {
                if (CutawayView.FacesCamera((Facing)side, yaw))
                {
                    sides |= 1 << side;
                }
            }

            return sides;
        }

        private void Apply(int floor, float yaw)
        {
            StartHouseParts parts = _house.Parts;
            parts.ShowUpTo(floor == NobodyInside ? parts.FloorCount : floor);
            float cutHeight = _house.Frame.LevelHeight(Math.Max(floor, 0)) + _cutawayWallMetres;
            foreach (ICutawayPart wall in parts.OuterWalls)
            {
                if (floor == NobodyInside)
                {
                    wall.Restore();
                }
                else if (wall.Floor > floor)
                {
                    wall.Hide();
                }
                else if (wall.Floor == floor && CutawayView.FacesCamera(wall.Outward, yaw))
                {
                    wall.Cut(cutHeight);
                }
                else
                {
                    wall.Restore();
                }
            }
        }
    }
}
