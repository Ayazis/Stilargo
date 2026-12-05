using System;
using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.Fog;

namespace Stilargo.Tests.EditMode.Fog
{
    /// <summary>
    /// The faster fog must show exactly what the old one showed: random towns, sources that stand still, step within
    /// their cell, walk, climb and leave, compared cell by cell with <see cref="ReferenceFog"/> after every refresh.
    /// </summary>
    public sealed class FogEquivalenceTests
    {
        private const int Width = 40;
        private const int Height = 32;
        private const int SourceCount = 6;
        private const int RefreshCount = 12;
        private const float MapMarginMetres = 4f;
        private const float MinRadiusMetres = 0.3f;
        private const float MaxRadiusMetres = 14f;
        private const int BuildingCount = 18;
        private const int MaxBuildingSideCells = 6;
        private const float NudgeWithinCellShare = 0.1f;

        // Includes heights equal to eye heights below, and an eye level below the ground.
        private static readonly float[] ObstacleHeights = { 0f, 1.7f, 3f, 6f, 9f };
        private static readonly float[] EyeHeights = { -1f, 0f, 1.7f, 2.5f, 3f, 4.7f, 7.7f, 12f };

        private readonly List<FakeVisionSource> _sources = new List<FakeVisionSource>();
        private Random _random;
        private VisibilityGrid _grid;
        private ReferenceFog _reference;

        [Test]
        public void MatchesTheOldFog_WithoutABlocker([Values(1, 2, 3)] int seed)
        {
            const float cellSize = 1f;
            _random = new Random(seed);
            _grid = new VisibilityGrid(Width, Height, cellSize);
            _reference = new ReferenceFog(Width, Height, cellSize, null);

            RunAndCompare();
        }

        [Test]
        public void MatchesTheOldFog_WithBuildings(
            [Values(11, 12, 13, 14, 15, 16)] int seed,
            [Values(0.5f, 0.7f, 1f, 2f)] float cellSize)
        {
            _random = new Random(seed);
            var blocker = new HeightMapBlocker(RandomTown());
            _grid = new VisibilityGrid(Width, Height, cellSize);
            _grid.UseSightBlocker(blocker);
            _reference = new ReferenceFog(Width, Height, cellSize, blocker);

            RunAndCompare();
        }

        private float MapWidth => Width * _grid.CellSize;

        private float MapHeight => Height * _grid.CellSize;

        private void RunAndCompare()
        {
            _sources.Clear();
            for (int i = 0; i < SourceCount; i++)
            {
                AddSource();
            }

            for (int refresh = 0; refresh < RefreshCount; refresh++)
            {
                _grid.Refresh();
                _reference.Refresh(_sources);
                AssertSameStates(refresh);
                ChangeSources();
            }
        }

        private void AddSource()
        {
            var source = new FakeVisionSource(Between(0f, MapWidth), Between(0f, MapHeight), RandomRadius())
            {
                EyeHeightMetres = Pick(EyeHeights)
            };
            _sources.Add(source);
            _grid.Register(source);
        }

        // Each source either stays, nudges within its cell, walks (sometimes off the map), changes eye height or
        // radius; now and then one leaves and another joins.
        private void ChangeSources()
        {
            foreach (FakeVisionSource source in _sources)
            {
                Change(source);
            }

            if (_random.Next(3) == 0)
            {
                FakeVisionSource leaving = _sources[_random.Next(_sources.Count)];
                Assert.IsTrue(_grid.Unregister(leaving));
                _sources.Remove(leaving);
                AddSource();
            }
        }

        private void Change(FakeVisionSource source)
        {
            float cell = _grid.CellSize;
            switch (_random.Next(6))
            {
                case 0:
                    break;
                case 1:
                    source.Position = new WorldPoint(source.Position.X + (cell * NudgeWithinCellShare), source.Position.Z);
                    break;
                case 2:
                    source.Position = new WorldPoint(
                        Between(-MapMarginMetres, MapWidth + MapMarginMetres),
                        Between(-MapMarginMetres, MapHeight + MapMarginMetres));
                    break;
                case 3:
                    source.EyeHeightMetres = Pick(EyeHeights);
                    break;
                case 4:
                    source.VisionRadius = RandomRadius();
                    break;
                default:
                    source.Position = new WorldPoint(source.Position.X + cell, source.Position.Z - cell);
                    break;
            }
        }

        private float[,] RandomTown()
        {
            var heights = new float[Width, Height];
            for (int i = 0; i < BuildingCount; i++)
            {
                int left = _random.Next(Width);
                int bottom = _random.Next(Height);
                int right = Math.Min(Width - 1, left + _random.Next(1, MaxBuildingSideCells + 1));
                int top = Math.Min(Height - 1, bottom + _random.Next(1, MaxBuildingSideCells + 1));
                float height = Pick(ObstacleHeights);
                for (int x = left; x <= right; x++)
                {
                    for (int y = bottom; y <= top; y++)
                    {
                        heights[x, y] = height;
                    }
                }
            }

            return heights;
        }

        private void AssertSameStates(int refresh)
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (_grid.GetState(x, y) != _reference.GetState(x, y))
                    {
                        Assert.Fail($"Refresh {refresh}, cell ({x}, {y}): {_grid.GetState(x, y)} but the old fog gave {_reference.GetState(x, y)}.");
                    }
                }
            }
        }

        // Now and then a source that sees nothing, as a non-positive radius reveals no cell.
        private float RandomRadius()
        {
            return _random.Next(8) == 0 ? 0f : Between(MinRadiusMetres, MaxRadiusMetres);
        }

        private float Between(float min, float max)
        {
            return min + ((float)_random.NextDouble() * (max - min));
        }

        private float Pick(float[] values)
        {
            return values[_random.Next(values.Length)];
        }
    }
}
