using System;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>How much plaster is left in the start house and how stained its facade is, from <c>StartHouseWear.json</c>.</summary>
    public sealed class WallWearSettings
    {
        public const float DefaultGroundPlasterShare = 0.9f;
        public const float DefaultUpperPlasterShare = 0.8f;
        public const float DefaultShortestSheetMetres = 1.5f;
        public const float DefaultLongestSheetMetres = 5f;
        public const float DefaultRoofRunoffShare = 0.85f;
        public const float DefaultSillRunoffShare = 0.9f;
        public const float DefaultFootDampShare = 0.8f;
        public const float DefaultWallHoleShare = 0.35f;
        public const float DefaultInnerWallHoleShare = 0.4f;
        public const float DefaultFloorHoleShare = 0.9f;
        public const float DefaultFloorHoleOverhangMetres = 0.25f;
        private const float LeastSheetMetres = 0.5f;

        // Half a metre is the radius of a character: any more and they would stand in the hole.
        private const float MostOverhangMetres = 0.4f;

        /// <summary>Share of the length of the ground floor's walls that a sheet of plaster still hangs on (0–1).</summary>
        public float GroundPlasterShare { get; private set; } = DefaultGroundPlasterShare;

        /// <summary>The same for the storeys above, which are wetter. Walls under the open roof are not counted.</summary>
        public float UpperPlasterShare { get; private set; } = DefaultUpperPlasterShare;

        public float ShortestSheetMetres { get; private set; } = DefaultShortestSheetMetres;

        public float LongestSheetMetres { get; private set; } = DefaultLongestSheetMetres;

        /// <summary>Share of the long upper wall parts with a dark run-off below the roof edge (0–1).</summary>
        public float RoofRunoffShare { get; private set; } = DefaultRoofRunoffShare;

        /// <summary>Share of the windows with a run-off below the sill (0–1).</summary>
        public float SillRunoffShare { get; private set; } = DefaultSillRunoffShare;

        /// <summary>Share of the long ground-floor wall parts with damp and moss at the foot (0–1).</summary>
        public float FootDampShare { get; private set; } = DefaultFootDampShare;

        /// <summary>Share of the outer wall parts without a plaster joint that have a hole through them (0–1).</summary>
        public float HoleShare { get; private set; } = DefaultWallHoleShare;

        /// <summary>Share of the inner wall parts, a metre or longer, that have a hole through them (0–1).</summary>
        public float InnerHoleShare { get; private set; } = DefaultInnerWallHoleShare;

        /// <summary>Share of the floor parts that have rotted through where the boards are wettest (0–1).</summary>
        public float FloorHoleShare { get; private set; } = DefaultFloorHoleShare;

        /// <summary>How far the body of somebody who walks along a hole in the floor may hang over it; only their feet need boards.</summary>
        public float FloorHoleOverhangMetres { get; private set; } = DefaultFloorHoleOverhangMetres;

        public WallWearSettings WithFloorHoleOverhang(float metres)
        {
            if (!(metres >= 0f && metres <= MostOverhangMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(metres), metres, $"The floor hole overhang must be between 0 and {MostOverhangMetres}.");
            }

            FloorHoleOverhangMetres = metres;
            return this;
        }

        public WallWearSettings WithHoles(float wallShare, float innerWallShare, float floorShare)
        {
            HoleShare = RequireShare(wallShare, nameof(wallShare));
            InnerHoleShare = RequireShare(innerWallShare, nameof(innerWallShare));
            FloorHoleShare = RequireShare(floorShare, nameof(floorShare));
            return this;
        }

        public WallWearSettings WithPlaster(float groundShare, float upperShare)
        {
            GroundPlasterShare = RequireShare(groundShare, nameof(groundShare));
            UpperPlasterShare = RequireShare(upperShare, nameof(upperShare));
            return this;
        }

        public WallWearSettings WithSheets(float shortestMetres, float longestMetres)
        {
            if (!(shortestMetres >= LeastSheetMetres) || float.IsInfinity(shortestMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(shortestMetres), shortestMetres, $"Must be at least {LeastSheetMetres}.");
            }

            if (!(longestMetres >= shortestMetres) || float.IsInfinity(longestMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(longestMetres), longestMetres, $"Must be at least the shortest sheet, {shortestMetres}.");
            }

            ShortestSheetMetres = shortestMetres;
            LongestSheetMetres = longestMetres;
            return this;
        }

        public WallWearSettings WithStains(float roofRunoffShare, float sillRunoffShare, float footDampShare)
        {
            RoofRunoffShare = RequireShare(roofRunoffShare, nameof(roofRunoffShare));
            SillRunoffShare = RequireShare(sillRunoffShare, nameof(sillRunoffShare));
            FootDampShare = RequireShare(footDampShare, nameof(footDampShare));
            return this;
        }

        private static float RequireShare(float value, string name)
        {
            if (!(value >= 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be between 0 and 1.");
            }

            return value;
        }
    }
}
