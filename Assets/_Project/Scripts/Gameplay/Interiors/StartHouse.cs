using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>The built start house: its layout, where it stands, its parts and how it looks.</summary>
    public sealed class StartHouse
    {
        public StartHouse(InteriorLayout layout, StartHouseFrame frame, StartHouseParts parts)
        {
            Layout = layout ?? throw new ArgumentNullException(nameof(layout));
            Frame = frame ?? throw new ArgumentNullException(nameof(frame));
            Parts = parts ?? throw new ArgumentNullException(nameof(parts));
        }

        public InteriorLayout Layout { get; }

        public StartHouseFrame Frame { get; }

        public StartHouseParts Parts { get; }

        public int ViewedFloor { get; internal set; } = -1;

        /// <summary>World points on the start room's floor, nearest its middle first, for the starting characters.</summary>
        public IReadOnlyList<Vector3> StartPoints()
        {
            return Layout.StartCells().Select(cell => Frame.CellCentre(cell, 0)).ToList();
        }
    }
}
