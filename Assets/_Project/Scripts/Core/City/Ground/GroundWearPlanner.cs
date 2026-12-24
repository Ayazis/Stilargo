using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.City.Ground
{
    /// <summary>
    /// Decides where a century of neglect covered the town's ground. Soil and grass creep in from walls, lawns and the
    /// water, with ragged edges, and lie in patches on open stone; the middle of a street stays mostly paved, so the
    /// ways through town still read. Country roads far from any house are earth tracks with grass along them.
    /// </summary>
    public sealed class GroundWearPlanner
    {
        /// <summary>Distance between the plan's points: fine enough for ragged edges at the game's camera height.</summary>
        public const float StepMetres = 0.5f;

        private const float FineNoiseMetres = 1.3f;
        private const float BroadNoiseShare = 0.42f;

        // A cover's edge runs where lean + noise passes a half, over this much of a change.
        private const float Threshold = 0.5f;
        private const float EdgeSoftness = 0.07f;
        private const float EdgeLean = 0.62f;
        private const float WallGrassShare = 0.8f;
        private const float SoilReachFactor = 1.6f;
        private const float LawnWearReachMetres = 1.1f;
        private const float PavingSlope = 0.8f;

        private const float TownReachMetres = 12f;
        private const float CountryFromMetres = 24f;
        private const float CountrySoilLean = 0.55f;
        private const float VergeMetres = 2.6f;

        private const float StoneRelief = 0.15f;
        private const float SoilRelief = 0.6f;
        private const float FlatShoreMetres = 1f;

        private static readonly GroundWear BareSoil = new GroundWear(0f, 1f, 0f);

        private readonly GroundWearSettings _settings;

        public GroundWearPlanner(GroundWearSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <param name="layout">The town.</param>
        /// <param name="flatGrounds">Places under a floor that is seen from above: flat, bare soil, as nothing grows there.</param>
        /// <param name="seed">The same seed always gives the same ground.</param>
        public GroundWearPlan Plan(CityLayout layout, IReadOnlyList<GroundRect> flatGrounds, int seed)
        {
            if (layout == null || flatGrounds == null)
            {
                throw new ArgumentNullException(layout == null ? nameof(layout) : nameof(flatGrounds));
            }

            int width = (int)Math.Round(layout.Width * layout.CellSize / StepMetres);
            int depth = (int)Math.Round(layout.Height * layout.CellSize / StepMetres);
            var surroundings = new Surroundings(new GroundSurfaces(layout), width, depth);
            var noise = new Noise(seed, _settings.PatchSizeMetres);
            var wear = new GroundWear[width * depth];
            var heights = new float[width * depth];
            for (int index = 0; index < wear.Length; index++)
            {
                float east = ((index % width) + Threshold) * StepMetres;
                float north = ((index / width) + Threshold) * StepMetres;
                Place place = surroundings.At(index);
                noise.MoveTo(east, north);
                bool isUnderFloor = flatGrounds.Any(ground => ground.Contains(east, north));
                wear[index] = isUnderFloor ? BareSoil : WearOf(place, noise);
                bool isFlat = isUnderFloor || place.Surface == GroundSurface.Built;
                heights[index] = isFlat ? 0f : HeightOf(wear[index], place, noise);
            }

            return new GroundWearPlan((width, depth), StepMetres, wear, heights);
        }

        private GroundWear WearOf(Place place, Noise noise)
        {
            if (place.Surface == GroundSurface.Green)
            {
                float worn = Cover(Lean(place.ToStone, LawnWearReachMetres), noise.Ragged);
                return new GroundWear(0f, 1f, 1f - worn);
            }

            float country = Ramp((place.ToBuilt - TownReachMetres) / (CountryFromMetres - TownReachMetres));
            float edge = Math.Min(place.ToGreen, Math.Min(place.ToBuilt, place.ToWater));
            float soilLean = Math.Max(Lean(edge, _settings.EdgeReachMetres * SoilReachFactor), country * CountrySoilLean);
            float soil = Math.Max(Cover(soilLean, noise.Ragged), Patch(noise.SoilPatches, _settings.SoilPatchShare));

            float grassLean = Math.Max(Lean(place.ToGreen, _settings.EdgeReachMetres), WallGrassShare * Lean(Math.Min(place.ToBuilt, place.ToWater), _settings.EdgeReachMetres));
            grassLean = Math.Max(grassLean, country * Lean(place.ToGreen, VergeMetres));
            float grass = Math.Max(Cover(grassLean, noise.GrassRagged), Patch(noise.GrassPatches, _settings.GrassPatchShare));
            return new GroundWear(PavingOf(place, noise), soil, grass);
        }

        // The edge between street and square wanders a little to either side of the plot's line.
        private static float PavingOf(Place place, Noise noise)
        {
            float inside = place.Surface == GroundSurface.Paved ? place.ToUnpaved : -place.ToPaved;
            return Ramp(Threshold + ((inside + noise.Ragged - Threshold) * PavingSlope));
        }

        private float HeightOf(GroundWear wear, Place place, Noise noise)
        {
            float covered = Math.Max(wear.Grass, wear.Soil * SoilRelief);
            float share = Math.Max(StoneRelief * noise.Ragged, covered * Math.Max(Threshold, noise.GrassRagged));
            float shore = Math.Min(1f, place.ToWater / FlatShoreMetres);
            return _settings.MaxReliefMetres * Math.Min(1f, share) * shore;
        }

        // How strongly something leans towards being covered: most at the edge it grows from, nothing past its reach.
        private static float Lean(float distanceMetres, float reachMetres)
        {
            return EdgeLean * Math.Max(0f, 1f - (distanceMetres / reachMetres));
        }

        private static float Cover(float lean, float noise)
        {
            return lean <= 0f ? 0f : Ramp((lean + (noise * Threshold) - Threshold + EdgeSoftness) / (2f * EdgeSoftness));
        }

        // Broad noise is about evenly spread, so the part above 1 - share covers about that share of the ground.
        private static float Patch(float noise, float share)
        {
            return share <= 0f ? 0f : Ramp((noise - (1f - share) + EdgeSoftness) / (2f * EdgeSoftness)) * Ramp(share / EdgeSoftness);
        }

        private static float Ramp(float share)
        {
            float clamped = Math.Max(0f, Math.Min(1f, share));
            return clamped * clamped * (3f - (2f * clamped));
        }

        /// <summary>One point's surface and its distance in metres to each other sort of ground.</summary>
        private readonly struct Place
        {
            public Place(GroundSurface surface, Surroundings around, int index)
            {
                Surface = surface;
                ToGreen = around.ToGreen[index] * StepMetres;
                ToBuilt = around.ToBuilt[index] * StepMetres;
                ToWater = around.ToWater[index] * StepMetres;
                ToPaved = around.ToPaved[index] * StepMetres;
                ToUnpaved = around.ToUnpaved[index] * StepMetres;
                ToStone = around.ToStone[index] * StepMetres;
            }

            public GroundSurface Surface { get; }

            public float ToGreen { get; }

            public float ToBuilt { get; }

            public float ToWater { get; }

            public float ToPaved { get; }

            public float ToUnpaved { get; }

            /// <summary>To the nearest street or square.</summary>
            public float ToStone { get; }
        }

        private sealed class Surroundings
        {
            private readonly GroundSurface[] _surfaces;

            public Surroundings(GroundSurfaces surfaces, int width, int depth)
            {
                _surfaces = new GroundSurface[width * depth];
                for (int index = 0; index < _surfaces.Length; index++)
                {
                    _surfaces[index] = surfaces.At(((index % width) + Threshold) * StepMetres, ((index / width) + Threshold) * StepMetres);
                }

                ToGreen = DistanceField.To(index => _surfaces[index] == GroundSurface.Green, width, depth);
                ToBuilt = DistanceField.To(index => _surfaces[index] == GroundSurface.Built, width, depth);
                ToWater = DistanceField.To(index => _surfaces[index] == GroundSurface.Water, width, depth);
                ToPaved = DistanceField.To(index => _surfaces[index] == GroundSurface.Paved, width, depth);
                ToUnpaved = DistanceField.To(index => _surfaces[index] != GroundSurface.Paved, width, depth);
                ToStone = DistanceField.To(index => _surfaces[index] == GroundSurface.Street || _surfaces[index] == GroundSurface.Paved, width, depth);
            }

            public float[] ToGreen { get; }

            public float[] ToBuilt { get; }

            public float[] ToWater { get; }

            public float[] ToPaved { get; }

            public float[] ToUnpaved { get; }

            public float[] ToStone { get; }

            public Place At(int index)
            {
                return new Place(_surfaces[index], this, index);
            }
        }

        private sealed class Noise
        {
            private readonly ValueNoise _broad;
            private readonly ValueNoise _fine;
            private readonly ValueNoise _grassBroad;
            private readonly ValueNoise _grassFine;
            private readonly ValueNoise _soilPatches;
            private readonly ValueNoise _grassPatches;

            public Noise(int seed, float patchSizeMetres)
            {
                int next = seed;
                _broad = new ValueNoise(next++, patchSizeMetres);
                _fine = new ValueNoise(next++, FineNoiseMetres);
                _grassBroad = new ValueNoise(next++, patchSizeMetres);
                _grassFine = new ValueNoise(next++, FineNoiseMetres);
                _soilPatches = new ValueNoise(next++, patchSizeMetres);
                _grassPatches = new ValueNoise(next, patchSizeMetres);
            }

            /// <summary>Broad hills with fine ones on top, for ragged edges.</summary>
            public float Ragged { get; private set; }

            public float GrassRagged { get; private set; }

            public float SoilPatches { get; private set; }

            public float GrassPatches { get; private set; }

            public void MoveTo(float east, float north)
            {
                float fine = _fine.At(east, north);
                float grassFine = _grassFine.At(east, north);
                Ragged = Mix(_broad.At(east, north), fine);
                GrassRagged = Mix(_grassBroad.At(east, north), grassFine);
                SoilPatches = Mix(_soilPatches.At(east, north), fine, 0.8f);
                GrassPatches = Mix(_grassPatches.At(east, north), grassFine, 0.8f);
            }

            private static float Mix(float broad, float fine, float broadShare = BroadNoiseShare)
            {
                return (broad * broadShare) + (fine * (1f - broadShare));
            }
        }
    }
}
