using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Water;
using Stilargo.Gameplay.Water;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Tests.EditMode.Water
{
    /// <summary>Runs the real simulation on the graphics card; skipped on machines without one.</summary>
    public sealed class WaveFieldTests
    {
        private const float FrameSeconds = 1f / 60f;
        private const float PondMetres = 12.8f;
        private const float Middle = PondMetres * 0.5f;
        private const float SplashDepth = 0.2f;
        private const float SplashRadius = 0.35f;

        // Waves can't outrun sqrt(g * depth) in water of the default depth.
        private const float FastestMetresPerSecond = 2.81f;

        private static readonly GroundRect Pond = new GroundRect(0f, 0f, PondMetres, PondMetres);

        private RenderTexture _obstacles;
        private WaveField _field;

        [SetUp]
        public void SetUp()
        {
            if (!SystemInfo.supportsComputeShaders || !SystemInfo.supportsAsyncGPUReadback)
            {
                Assert.Ignore("Needs a graphics card.");
            }

            _obstacles = new RenderTexture(128, 128, 0, RenderTextureFormat.R8);
            FillObstacles(0f, 0f);
            _field = NewField(Pond);
        }

        [TearDown]
        public void TearDown()
        {
            _field?.Dispose();
            if (_obstacles != null)
            {
                _obstacles.Release();
                UnityEngine.Object.DestroyImmediate(_obstacles);
            }
        }

        [Test]
        public void Splash_SpreadsAsARingNoFasterThanWaterCarriesIt()
        {
            Throw(new Vector2(Middle, Middle));
            Run(1f, FrameSeconds);

            float front = (FastestMetresPerSecond * 1f) + (SplashRadius * 3f);
            Assert.Greater(HighestBetween(0.5f, front), SplashDepth * 0.02f, "No ring left the splash.");
            Assert.Less(HighestBetween(front, 100f), SplashDepth * 0.005f, "Something moved ahead of the fastest wave.");
        }

        [Test]
        public void Ring_IsRound()
        {
            Throw(new Vector2(Middle, Middle));
            Run(1f, FrameSeconds);

            NativeArray<Vector4> water = Read();
            int middle = _field.Grid.CellsAcross / 2;
            for (int cells = 4; cells < 30; cells++)
            {
                float east = HeightAt(water, middle + cells, middle);
                Assert.AreEqual(east, HeightAt(water, middle - 1 - cells, middle), 1e-4f);
                Assert.AreEqual(east, HeightAt(water, middle, middle + cells), 1e-3f);
            }
        }

        [Test]
        public void Waves_DoNotDependOnTheFrameRate()
        {
            using WaveField slow = NewField(Pond);
            Throw(new Vector2(Middle, Middle));
            Run(1f, 0.01f);
            NativeArray<Vector4> expected = Read();
            Vector4[] smooth = expected.ToArray();

            var splash = new WaveDisturbances();
            splash.Add(new WaveSplash(new Vector2(Middle, Middle), SplashRadius, SplashDepth));
            // The splash goes in after its frame's step, so both waters get theirs at the end of the first step.
            slow.Step(splash, 0f, 0.01f);
            splash.Clear();
            for (int frame = 0; frame < 10; frame++)
            {
                slow.Step(splash, 0f, 0.1f);
            }

            NativeArray<Vector4> actual = Read(slow);
            for (int cell = 0; cell < smooth.Length; cell += 37)
            {
                Assert.AreEqual(smooth[cell].x, actual[cell].x, SplashDepth * 0.01f);
            }
        }

        [Test]
        public void Waves_DieOutAndNeverBlowUp()
        {
            Throw(new Vector2(1f, 2f));
            Run(1f, 0.1f);
            float early = Highest(Read());
            Run(25f, 0.1f);

            float late = Highest(Read());
            Assert.Less(early, SplashDepth);
            Assert.Less(late, early * 0.05f);
        }

        [Test]
        public void Banks_ThrowWavesBack()
        {
            // Close to the west bank: only what it sends back can make the water behind the splash move again.
            Throw(new Vector2(1.5f, Middle));
            Run(1.6f, FrameSeconds);

            NativeArray<Vector4> water = Read();
            float atBank = 0f;
            for (int cell = 0; cell < 3; cell++)
            {
                atBank = Mathf.Max(atBank, Mathf.Abs(HeightAt(water, cell, _field.Grid.CellsAcross / 2)));
            }

            Assert.Greater(atBank, SplashDepth * 0.01f);
            // A bank that throws waves back has level water against it, however steep the waves are next to it. The first
            // cell's middle lies half a cell away, so it is nearly level.
            int row = _field.Grid.CellsAcross / 2 * _field.Grid.CellsAlong;
            float steepest = 0f;
            for (int cell = 0; cell < 20; cell++)
            {
                steepest = Mathf.Max(steepest, Mathf.Abs(water[row + cell].y));
            }

            Assert.Less(Mathf.Abs(water[row].y), steepest * 0.4f);
        }

        [Test]
        public void SolidObstacle_SheltersTheWaterBehindIt()
        {
            FillObstacles(0.6f, 0.72f);
            Throw(new Vector2(PondMetres * 0.45f, Middle));
            Run(2f, FrameSeconds);

            NativeArray<Vector4> water = Read();
            int row = _field.Grid.CellsAcross / 2;
            int across = _field.Grid.CellsAlong / 2;
            float before = HighestAlong(water, row, (across * 20 / 100, across * 58 / 100));
            float behind = HighestAlong(water, row, (across * 75 / 100, across * 98 / 100));
            Assert.Less(behind, before * 0.15f);
        }

        [Test]
        public void Hull_PressesTheWaterDownAndLeavesAWake()
        {
            const float Draught = 0.1f;
            const float SailSeconds = 2.5f;
            var touching = new WaveDisturbances();
            for (float time = 0f; time < SailSeconds; time += FrameSeconds)
            {
                touching.Clear();
                touching.TryAdd(new WaveHull(new Vector2(3f + (time * 2f), Middle), Vector2.right, (new Vector2(1.2f, 0.5f), Draught)));
                _field.Step(touching, 0f, FrameSeconds);
            }

            NativeArray<Vector4> water = Read();
            float cell = _field.Grid.CellMetresAlong;
            int row = _field.Grid.CellsAcross / 2;
            Assert.Less(HeightAt(water, Mathf.RoundToInt((3f + (SailSeconds * 2f)) / cell), row), -Draught * 0.4f);
            float behind = HighestAlong(water, row, (Mathf.RoundToInt(3f / cell), Mathf.RoundToInt(6f / cell)));
            Assert.Greater(behind, Draught * 0.03f);
        }

        [TestCase(1f / 120f)]
        [TestCase(1f / 15f)]
        public void Wind_KeepsItsWavesAtTheirHeightAtAnyFrameRate(float frameSeconds)
        {
            const float WaveHeight = 0.08f;
            using WaveField windy = NewField(Pond, WaveHeight);
            var nothing = new WaveDisturbances();

            windy.Step(nothing, 0f, frameSeconds);
            Assert.AreEqual(WaveHeight, FourDeviations(Read(windy)), WaveHeight * 0.25f, "The first step starts with all of the wind's waves.");

            for (float time = 0f; time < 12f; time += frameSeconds)
            {
                windy.Step(nothing, 0f, frameSeconds);
            }

            Assert.AreEqual(WaveHeight, FourDeviations(Read(windy)), WaveHeight * 0.25f, "Later steps keep them up.");
        }

        [Test]
        public void LongWater_ForgetsWavesTheViewLeftBehind()
        {
            using WaveField canal = NewField(new GroundRect(0f, 0f, 200f, 12.8f));
            var splash = new WaveDisturbances();
            splash.Add(new WaveSplash(new Vector2(30f, 6f), SplashRadius, SplashDepth));
            canal.Step(splash, 30f, FrameSeconds);
            splash.Clear();
            canal.Step(splash, 30f, FrameSeconds);
            Assert.Greater(Highest(Read(canal)), SplashDepth * 0.3f);

            canal.Step(splash, 170f, FrameSeconds);
            canal.Step(splash, 170f, FrameSeconds);

            Assert.Less(Highest(Read(canal)), SplashDepth * 0.02f);
        }

        // Without wind, unless a test is about it, so only what the test does moves the water.
        private WaveField NewField(GroundRect water, float windWaveHeightMetres = 0f)
        {
            WaterWavesSettings settings = new WaterWavesSettings().WithWind(windWaveHeightMetres, 1.6f);
            return new WaveField(new WaveGrid(water, settings.HighCellMetres, settings.WindowMetres), settings, _obstacles);
        }

        private void Throw(Vector2 place)
        {
            var splash = new WaveDisturbances();
            splash.Add(new WaveSplash(place, SplashRadius, SplashDepth));
            _field.Step(splash, 0f, FrameSeconds);
        }

        private void Run(float seconds, float stepSeconds)
        {
            var nothing = new WaveDisturbances();
            int steps = Mathf.RoundToInt(seconds / stepSeconds);
            for (int step = 0; step < steps; step++)
            {
                _field.Step(nothing, 0f, stepSeconds);
            }
        }

        // Solid between two shares of the pond's length, over its whole width.
        private void FillObstacles(float from, float to)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _obstacles;
            GL.Clear(false, true, Color.clear);
            if (to > from)
            {
                GL.Viewport(new Rect(from * _obstacles.width, 0f, (to - from) * _obstacles.width, _obstacles.height));
                var white = new Material(Shader.Find("Hidden/Internal-Colored"));
                white.SetPass(0);
                GL.PushMatrix();
                GL.LoadOrtho();
                GL.Begin(GL.QUADS);
                GL.Color(Color.white);
                GL.Vertex3(0f, 0f, 0f);
                GL.Vertex3(0f, 1f, 0f);
                GL.Vertex3(1f, 1f, 0f);
                GL.Vertex3(1f, 0f, 0f);
                GL.End();
                GL.PopMatrix();
                UnityEngine.Object.DestroyImmediate(white);
            }

            RenderTexture.active = previous;
        }

        private NativeArray<Vector4> Read()
        {
            return Read(_field);
        }

        private static NativeArray<Vector4> Read(WaveField field)
        {
            AsyncGPUReadbackRequest request = AsyncGPUReadback.Request(field.Surface, 0, TextureFormat.RGBAFloat);
            request.WaitForCompletion();
            Assert.IsFalse(request.hasError);
            return request.GetData<Vector4>();
        }

        private float HeightAt(NativeArray<Vector4> water, int along, int across)
        {
            return water[(across * _field.Grid.CellsAlong) + along].x;
        }

        private static float Highest(NativeArray<Vector4> water)
        {
            float highest = 0f;
            foreach (Vector4 cell in water)
            {
                Assert.IsFalse(float.IsNaN(cell.x));
                highest = Mathf.Max(highest, Mathf.Abs(cell.x));
            }

            return highest;
        }

        // What seafarers call the height of a sea.
        private static float FourDeviations(NativeArray<Vector4> water)
        {
            double squares = 0d;
            foreach (Vector4 cell in water)
            {
                squares += (double)cell.x * cell.x;
            }

            return 4f * Mathf.Sqrt((float)(squares / water.Length));
        }

        private float HighestAlong(NativeArray<Vector4> water, int row, (int From, int To) cells)
        {
            float highest = 0f;
            for (int cell = cells.From; cell < cells.To; cell++)
            {
                highest = Mathf.Max(highest, Mathf.Abs(HeightAt(water, cell, row)));
            }

            return highest;
        }

        // By distance from the middle of the pond; its mirrored half is left out.
        private float HighestBetween(float near, float far)
        {
            NativeArray<Vector4> water = Read();
            WaveGrid grid = _field.Grid;
            float highest = 0f;
            for (int across = 0; across < grid.CellsAcross; across++)
            {
                for (int along = 0; along < grid.CellsAlong / 2; along++)
                {
                    var place = new Vector2((along + 0.5f) * grid.CellMetresAlong, (across + 0.5f) * grid.CellMetresAcross);
                    float distance = Vector2.Distance(place, new Vector2(Middle, Middle));
                    if (distance >= near && distance < far)
                    {
                        highest = Mathf.Max(highest, Mathf.Abs(HeightAt(water, along, across)));
                    }
                }
            }

            return highest;
        }
    }
}
