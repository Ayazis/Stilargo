using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// A built walkable house: its layout, where it stands, its parts and how it looks. The start house, or another one
    /// from the same generator, such as the pharmacy.
    /// </summary>
    public sealed class StartHouse
    {
        private int _viewedFloor = -1;

        public StartHouse(InteriorLayout layout, StartHouseFrame frame, StartHouseParts parts)
        {
            Layout = layout ?? throw new ArgumentNullException(nameof(layout));
            Frame = frame ?? throw new ArgumentNullException(nameof(frame));
            Parts = parts ?? throw new ArgumentNullException(nameof(parts));
        }

        public InteriorLayout Layout { get; }

        public StartHouseFrame Frame { get; }

        public StartHouseParts Parts { get; }

        /// <summary>The loose props that stand about in its rooms; the layout knows nothing of them.</summary>
        public IReadOnlyList<DressingPiece> Props { get; private set; } = Array.Empty<DressingPiece>();

        public StartHouse WithProps(IReadOnlyList<DressingPiece> props)
        {
            Props = props ?? throw new ArgumentNullException(nameof(props));
            return this;
        }

        /// <summary>The sizes and times it was made with.</summary>
        public StartHouseSettings Settings => Frame.Settings;

        /// <summary>The floor the cutaway opens up; negative while the house is shown whole.</summary>
        public int ViewedFloor
        {
            get => _viewedFloor;
            internal set
            {
                if (_viewedFloor == value)
                {
                    return;
                }

                _viewedFloor = value;
                ViewedFloorChanged?.Invoke();
            }
        }

        public event Action ViewedFloorChanged;

        /// <summary>Whether a world point is on a floor of this house that the cutaway hides now.</summary>
        public bool IsCutAwayAt(Vector3 point)
        {
            return Frame.Contains(point) && CutawayView.IsCutAway(Frame.FloorOf(point), _viewedFloor);
        }

        /// <summary>Whether a world point is on a storey of this house below the one in view.</summary>
        public bool IsBelowViewAt(Vector3 point)
        {
            return Frame.Contains(point) && Frame.FloorOf(point) < _viewedFloor;
        }

        /// <summary>World points on the start room's floor, nearest its middle first, for the starting characters.</summary>
        public IReadOnlyList<Vector3> StartPoints()
        {
            return Layout.StartCells().Select(cell => Frame.CellCentre(cell, 0)).ToList();
        }
    }
}
