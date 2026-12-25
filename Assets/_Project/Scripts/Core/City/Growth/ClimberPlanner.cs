using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.City.Growth
{
    /// <summary>
    /// Decides which climbers grow up which walls: every house is heavily grown, lightly grown or almost bare, and its
    /// climbers take bare wall between the openings, the broad ones first. The same houses and seed always give the same plan.
    /// </summary>
    public sealed class ClimberPlanner
    {
        private const int HousePrime = 486187739;
        private const int TriesPerPatch = 24;
        private const float LeastHeightScale = 0.55f;
        private const float MostHeightScale = 1.6f;
        private const float LeastGrownShare = 0.6f;

        // The models are lacy: about half of the wall they take is leaves.
        private const float LeavesPerPatch = 0.55f;

        // A patch may hang over the end of a wall or a gap this much, so growth doesn't stop at a ruler's edge.
        private const float LeastWallShare = 0.9f;

        private static readonly ClimberPatch[] Patches =
        {
            new ClimberPatch("ClimberSpreadA", 4f, 5f),
            new ClimberPatch("ClimberSpreadB", 4f, 5f),
            new ClimberPatch("ClimberColumnA", 1.5f, 6f),
            new ClimberPatch("ClimberColumnB", 1.75f, 6f),
        };

        // Hangs down from the top of the wall, so its foot is the eave line.
        private static readonly ClimberPatch Eave = new ClimberPatch("ClimberEave", 4f, 1.4f);
        private const double EaveChance = 0.8;
        private const float EaveWallShare = 0.8f;

        private readonly ClimberSettings _settings;

        public ClimberPlanner(ClimberSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <param name="houses">Per house the sides that can be seen, so none against a neighbour.</param>
        public IReadOnlyList<ClimberSpot> Plan(IReadOnlyList<IReadOnlyList<WallFace>> houses, int seed)
        {
            if (houses == null)
            {
                throw new ArgumentNullException(nameof(houses));
            }

            var spots = new List<ClimberSpot>();
            for (int index = 0; _settings.IsEnabled && index < houses.Count; index++)
            {
                var random = new Random(unchecked(seed + ((index + 1) * HousePrime)));
                float cover = CoverOf(random.NextDouble());
                foreach (WallFace face in houses[index].Where(_ => cover > 0f))
                {
                    AddClimbers(face, cover, random, spots);
                    if (cover >= _settings.HeavyCover)
                    {
                        AddEaves(face, random, spots);
                    }
                }
            }

            return spots;
        }

        private float CoverOf(double roll)
        {
            if (roll < _settings.HeavyShare)
            {
                return _settings.HeavyCover;
            }

            return roll < _settings.HeavyShare + _settings.LightShare ? _settings.LightCover : 0f;
        }

        private void AddClimbers(WallFace face, float cover, Random random, List<ClimberSpot> spots)
        {
            var taken = new bool[face.Columns];
            float cellArea = face.CellMetres * face.CellMetres;
            float wanted = cover * cellArea * Enumerable.Range(0, face.Rows).Sum(row => Enumerable.Range(0, face.Columns).Count(column => face.At(column, row) == WallCell.Wall));
            int clearance = (int)Math.Ceiling(_settings.OpeningClearanceMetres / face.CellMetres);
            foreach (IGrouping<float, ClimberPatch> size in Patches.GroupBy(patch => patch.WidthMetres).OrderByDescending(group => group.Key))
            {
                ClimberPatch[] forms = size.ToArray();
                int columns = (int)Math.Round(size.Key / face.CellMetres);
                for (int attempt = 0; attempt < TriesPerPatch && wanted > 0f && columns <= face.Columns; attempt++)
                {
                    int first = random.Next(face.Columns - columns + 1);
                    ClimberPatch patch = forms[random.Next(forms.Length)];
                    int rows = taken.Skip(first).Take(columns).Any(isTaken => isTaken) ? 0 : FreeRows(face, first, columns, clearance);
                    float height = Math.Min(rows * face.CellMetres, patch.HeightMetres * MostHeightScale);
                    if (height < patch.HeightMetres * LeastHeightScale)
                    {
                        continue;
                    }

                    // Some climbers have reached the top, others are still on their way.
                    float grown = Math.Min(1f, LeastGrownShare + (float)random.NextDouble());
                    float scale = Math.Max(LeastHeightScale, height / patch.HeightMetres * grown);
                    float reach = face.ReachBetween(first, columns, rows);
                    spots.Add(new ClimberSpot(patch, face.PointAt(first + (columns * 0.5f), reach), scale));
                    wanted -= patch.WidthMetres * patch.HeightMetres * scale * LeavesPerPatch;
                    for (int column = first; column < first + columns; column++)
                    {
                        taken[column] = true;
                    }
                }
            }
        }

        private static void AddEaves(WallFace face, Random random, List<ClimberSpot> spots)
        {
            int columns = (int)Math.Round(Eave.WidthMetres / face.CellMetres);
            int rows = (int)Math.Ceiling(Eave.HeightMetres / face.CellMetres);
            for (int first = 0; first + columns <= face.Columns; first += columns)
            {
                int top = Enumerable.Range(first, columns).Min(face.TopRowOf);
                if (random.NextDouble() < EaveChance && top >= rows && IsBareWall(face, (first, columns), (top - rows + 1, rows)))
                {
                    float reach = face.ReachBetween(first, columns, face.Rows);
                    spots.Add(new ClimberSpot(Eave, face.PointAt(first + (columns * 0.5f), reach).RaisedTo((top + 1) * face.CellMetres), 1f));
                }
            }
        }

        // A drape may hang over the top of a shutter, not over a window.
        private static bool IsBareWall(WallFace face, (int First, int Count) columns, (int First, int Count) rows)
        {
            int wall = Enumerable.Range(rows.First, rows.Count).Sum(row =>
                Enumerable.Range(columns.First, columns.Count).Count(column => face.At(column, row) == WallCell.Wall));
            return wall >= rows.Count * columns.Count * EaveWallShare;
        }

        // How many rows up from the ground are wall without an opening in or right beside them.
        private static int FreeRows(WallFace face, int first, int columns, int clearance)
        {
            for (int row = 0; row < face.Rows; row++)
            {
                int wall = 0;
                for (int column = first - clearance; column < first + columns + clearance; column++)
                {
                    WallCell cell = face.At(column, row);
                    if (cell == WallCell.Opening)
                    {
                        return Math.Max(0, row - clearance);
                    }

                    bool isInside = column >= first && column < first + columns;
                    wall += isInside && cell == WallCell.Wall ? 1 : 0;
                }

                if (wall < columns * LeastWallShare)
                {
                    return row;
                }
            }

            return face.Rows;
        }
    }
}
