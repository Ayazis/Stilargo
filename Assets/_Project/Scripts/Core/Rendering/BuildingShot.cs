using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// A photo tour shot framed on one building of the town, so a review can look at a facade or roof without
    /// knowing map coordinates. The camera looks at the building from its street side: at the middle of its front, or
    /// at its roof from above. Heights are counted from the aimed-at point, not from the ground. It frames either a
    /// building of the town by index or the showcase house in the countryside (<see cref="ShowcaseHouse"/>).
    /// </summary>
    public sealed class BuildingShot : IPhotoShot
    {
        public const float DefaultHeightMetres = 20f;
        public const float DefaultPitchDegrees = 40f;

        private const float HalfTurnDegrees = 180f;
        private const float FullTurnDegrees = 360f;
        private const float Half = 0.5f;

        // Only aims the camera; the models' real storey height may differ a little.
        private const float TypicalStoreyMetres = 3f;

        private readonly Func<CityLayout, Plot> _plotIn;

        private float _heightMetres = DefaultHeightMetres;
        private float _pitchDegrees = DefaultPitchDegrees;
        private float _yawOffsetDegrees;

        /// <param name="buildingIndex">Index into <see cref="BuildingsOf"/>: the town's plots that carry a building, in layout order.</param>
        public BuildingShot(string name, int buildingIndex, PhotoSubject subject)
            : this(name, subject, layout => BuildingAt(layout, name, buildingIndex))
        {
            if (buildingIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(buildingIndex), buildingIndex, "Must not be negative.");
            }
        }

        private BuildingShot(string name, PhotoSubject subject, Func<CityLayout, Plot> plotIn)
        {
            PhotoPose.RequireName(name);
            Name = name;
            Subject = subject;
            _plotIn = plotIn;
        }

        /// <summary>A shot of the showcase house, the test house that stands on its own outside the town's streets.</summary>
        public static BuildingShot OfShowcaseHouse(string name, PhotoSubject subject)
        {
            return new BuildingShot(name, subject, layout => ShowcaseHouse.Place(layout).House);
        }

        public string Name { get; }

        public PhotoSubject Subject { get; }

        /// <summary>The town's plots that carry a building; a shot's index counts in this list.</summary>
        public static IReadOnlyList<Plot> BuildingsOf(CityLayout layout)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            return layout.Plots.Where(plot => plot.HasBuilding).ToList();
        }

        /// <summary>One line telling a reviewer what and where a building is, to pick shots by.</summary>
        public static string Describe(Plot plot, float cellSize)
        {
            if (plot == null)
            {
                throw new ArgumentNullException(nameof(plot));
            }

            FrontEdge front = FrontEdge.Of(plot, cellSize);
            return $"{plot.Use} {plot.Style}, {plot.Storeys} storeys, front {front.Facing} at ({front.CentreX:0}, {front.CentreZ:0}), {front.LengthMetres:0} m wide";
        }

        /// <summary>The same shot from another camera height and tilt; checked like a <see cref="PhotoPose"/>.</summary>
        public BuildingShot WithCamera(float heightMetres, float pitchDegrees)
        {
            PhotoPose.RequireCamera(heightMetres, pitchDegrees);
            _heightMetres = heightMetres;
            _pitchDegrees = pitchDegrees;
            return this;
        }

        /// <summary>
        /// The same shot with the camera swung around the aimed-at point (positive clockwise seen from above), so it
        /// can look along a narrow street at a front instead of standing in the houses across it.
        /// </summary>
        public BuildingShot WithYawOffset(float yawOffsetDegrees)
        {
            if (!float.IsFinite(yawOffsetDegrees))
            {
                throw new ArgumentOutOfRangeException(nameof(yawOffsetDegrees), yawOffsetDegrees, "Must be a finite number.");
            }

            _yawOffsetDegrees = yawOffsetDegrees;
            return this;
        }

        public PhotoPose PoseIn(CityLayout layout)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            Plot plot = _plotIn(layout);
            FrontEdge front = FrontEdge.Of(plot, layout.CellSize);
            bool isFront = Subject == PhotoSubject.Front;
            (float focusX, float focusZ) = isFront ? (front.CentreX, front.CentreZ) : CentreOf(plot.Area, layout.CellSize);
            float wallHeight = plot.Storeys * TypicalStoreyMetres;
            float lookingAtFront = (((front.YawDegrees + HalfTurnDegrees + _yawOffsetDegrees) % FullTurnDegrees) + FullTurnDegrees) % FullTurnDegrees;
            return new PhotoPose(Name, focusX, focusZ, _heightMetres, _pitchDegrees, lookingAtFront)
                .WithFocusHeight(isFront ? wallHeight * Half : wallHeight);
        }

        private static Plot BuildingAt(CityLayout layout, string name, int buildingIndex)
        {
            IReadOnlyList<Plot> buildings = BuildingsOf(layout);
            if (buildingIndex >= buildings.Count)
            {
                throw new InvalidOperationException($"Shot '{name}' asks for building {buildingIndex}, but the town has {buildings.Count} (0 to {buildings.Count - 1}).");
            }

            return buildings[buildingIndex];
        }

        private static (float X, float Z) CentreOf(GridRect area, float cellSize)
        {
            return ((area.Min.X + (area.Width * Half)) * cellSize, (area.Min.Y + (area.Height * Half)) * cellSize);
        }
    }
}
