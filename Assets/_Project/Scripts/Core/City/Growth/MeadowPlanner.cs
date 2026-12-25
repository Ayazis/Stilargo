using System;
using System.Collections.Generic;
using Stilargo.Core.City.Ground;
using Stilargo.Core.City.Remains;

namespace Stilargo.Core.City.Growth
{
    /// <summary>
    /// Lays patches of wild grass wherever the ground is green: tall in the open, mixed with weeds in places, and short on
    /// winding trodden paths, at ragged edges and round old things. The same ground and seed always give the same meadow.
    /// </summary>
    public sealed class MeadowPlanner
    {
        private const float Half = 0.5f;
        private const float FullTurnDegrees = 360f;
        private const float JitterShare = 0.6f;

        // Half the width of a patch: grass at the water's edge leans over the quay, not over the canal.
        private const float PatchReachMetres = 0.7f;
        private const float EdgeGrass = 0.8f;
        private const float WeedPatchMetres = 9f;
        private const float HeightPatchMetres = 6f;
        private const int SeedOffset = 70921;

        // Value noise crowds round its middle, so a band there covers about this much more than its width.
        private const float NoiseCrowding = 1.6f;

        private readonly MeadowSettings _settings;

        public MeadowPlanner(MeadowSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public IReadOnlyList<MeadowSpot> Plan(MeadowSite site, int seed)
        {
            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }

            GroundWearPlan ground = site.Ground;
            var spots = new List<MeadowSpot>();
            if (!_settings.IsEnabled)
            {
                return spots;
            }

            float spacing = _settings.TileSpacingMetres;
            int columns = (int)(ground.Width * ground.StepMetres / spacing);
            int rows = (int)(ground.Depth * ground.StepMetres / spacing);
            HashSet<GridPosition> besideThings = SquaresOf(site.Things, spacing);
            var random = new Random(seed + SeedOffset);
            var paths = new ValueNoise(seed + 1, _settings.PathSpacingMetres);
            var weeds = new ValueNoise(seed + 2, WeedPatchMetres);
            var heights = new ValueNoise(seed + 3, HeightPatchMetres);
            for (int index = 0; index < columns * rows; index++)
            {
                float x = ((index % columns) + Half + Jitter(random)) * spacing;
                float z = ((index / columns) + Half + Jitter(random)) * spacing;
                float yaw = (float)random.NextDouble() * FullTurnDegrees;
                bool isFormA = random.Next(2) == 0;
                float grass = ground.Nearest(x, z).Grass;
                if (grass < _settings.LeastGrass || site.IsWaterWithin(new GroundPose(x, z, yaw), PatchReachMetres))
                {
                    continue;
                }

                bool isShort = grass < EdgeGrass || IsPath(paths.At(x, z)) || besideThings.Contains(new GridPosition(index % columns, index / columns));
                MeadowTile grown = weeds.At(x, z) < _settings.MixedShare ? MeadowTile.Mixed : isFormA ? MeadowTile.TallA : MeadowTile.TallB;
                float height = 1f + (_settings.HeightVariation * ((2f * heights.At(x, z)) - 1f));
                spots.Add(new MeadowSpot(isShort ? MeadowTile.Short : grown, new GroundPose(x, z, yaw).RaisedTo(ground.HeightAt(x, z)), height));
            }

            return spots;
        }

        // The line along which smooth hills are half high winds through the field like a trodden path.
        private bool IsPath(float hill)
        {
            return Math.Abs(hill - Half) * 2f * NoiseCrowding < _settings.PathShare;
        }

        private HashSet<GridPosition> SquaresOf(IEnumerable<GroundPose> things, float spacing)
        {
            var squares = new HashSet<GridPosition>();
            int reach = (int)Math.Ceiling(_settings.PropClearanceMetres / spacing);
            foreach (GroundPose thing in things)
            {
                int column = (int)Math.Floor(thing.X / spacing);
                int row = (int)Math.Floor(thing.Z / spacing);
                for (int index = 0; index < ((2 * reach) + 1) * ((2 * reach) + 1); index++)
                {
                    var square = new GridPosition(column - reach + (index % ((2 * reach) + 1)), row - reach + (index / ((2 * reach) + 1)));
                    var middle = new GroundPose((square.X + Half) * spacing, (square.Y + Half) * spacing, 0f);
                    if (middle.DistanceTo(thing) <= _settings.PropClearanceMetres + (spacing * Half))
                    {
                        squares.Add(square);
                    }
                }
            }

            return squares;
        }

        private static float Jitter(Random random)
        {
            return ((float)random.NextDouble() - Half) * JitterShare;
        }
    }
}
