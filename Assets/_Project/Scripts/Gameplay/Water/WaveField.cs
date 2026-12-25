using System;
using System.Collections.Generic;
using Stilargo.Core.Water;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Stilargo.Gameplay.Water
{
    /// <summary>
    /// The simulated surface of one water, computed on the graphics card by <c>WaterWaves.compute</c>, which explains how.
    /// One step costs a few passes over the cells whatever happens in the water.
    /// </summary>
    internal sealed class WaveField : IDisposable
    {
        private const string ShaderPath = "WaterWaves";
        private const int TileCells = 8;

        // A longer frame plays in slow motion rather than letting a hull jump.
        private const float LongestStepSeconds = 0.1f;

        private static readonly int From = Shader.PropertyToID("_From");
        private static readonly int To = Shader.PropertyToID("_To");
        private static readonly int DriftFrom = Shader.PropertyToID("_DriftFrom");
        private static readonly int DriftTo = Shader.PropertyToID("_DriftTo");
        private static readonly int SurfaceTo = Shader.PropertyToID("_Surface");
        private static readonly int SurfaceNow = Shader.PropertyToID("_SurfaceNow");
        private static readonly int Obstacles = Shader.PropertyToID("_Obstacles");
        private static readonly int Splashes = Shader.PropertyToID("_Splashes");
        private static readonly int Bodies = Shader.PropertyToID("_Bodies");
        private static readonly int Places = Shader.PropertyToID("_Places");
        private static readonly int Heights = Shader.PropertyToID("_Heights");
        private static readonly int CellsAlong = Shader.PropertyToID("_CellsAlong");
        private static readonly int CellsAcross = Shader.PropertyToID("_CellsAcross");
        private static readonly int CellMetres = Shader.PropertyToID("_CellMetres");
        private static readonly int WaterMetres = Shader.PropertyToID("_WaterMetres");
        private static readonly int LineCells = Shader.PropertyToID("_LineCells");
        private static readonly int LineBits = Shader.PropertyToID("_LineBits");
        private static readonly int StepSeconds = Shader.PropertyToID("_StepSeconds");
        private static readonly int Depth = Shader.PropertyToID("_Depth");
        private static readonly int Damping = Shader.PropertyToID("_Damping");
        private static readonly int RippleDamping = Shader.PropertyToID("_RippleDamping");
        private static readonly int IsWindow = Shader.PropertyToID("_IsWindow");
        private static readonly int StartCell = Shader.PropertyToID("_StartCell");
        private static readonly int PreviousStartCell = Shader.PropertyToID("_PreviousStartCell");
        private static readonly int SplashCount = Shader.PropertyToID("_SplashCount");
        private static readonly int BodyCount = Shader.PropertyToID("_BodyCount");
        private static readonly int PlaceCount = Shader.PropertyToID("_PlaceCount");
        private static readonly int WindDeviations = Shader.PropertyToID("_WindDeviations");
        private static readonly int Moment = Shader.PropertyToID("_Moment");
        private static readonly int IsFresh = Shader.PropertyToID("_IsFresh");
        private static readonly int FoamSeconds = Shader.PropertyToID("_FoamSeconds");
        private static readonly int DuckweedSeconds = Shader.PropertyToID("_DuckweedSeconds");

        private static readonly int SheetSurface = Shader.PropertyToID("_WaveSurface");
        private static readonly int SheetDrift = Shader.PropertyToID("_WaveDrift");
        private static readonly int SheetPlace = Shader.PropertyToID("_WavePlace");
        private static readonly int SheetWindow = Shader.PropertyToID("_WaveWindow");

        private readonly WaveGrid _grid;
        private readonly WaveWindow _window;
        private readonly WaterWavesSettings _settings;
        private readonly Texture _obstacles;
        private readonly ComputeShader _shader;
        private readonly CommandBuffer _commands = new CommandBuffer { name = "Water waves" };
        private readonly GraphicsBuffer _splashes;
        private readonly GraphicsBuffer _hulls;
        private readonly GraphicsBuffer _wind;
        private readonly int _acrossToWaves;
        private readonly int _alongAndStep;
        private readonly int _acrossToHeights;
        private readonly int _settle;
        private readonly int _probe;
        private readonly int _clear;
        private readonly RenderTexture _state;
        private readonly RenderTexture _spare;
        private readonly RenderTexture _surface;
        private int _moment;
        private bool _isFresh;
        private RenderTexture _drift;
        private RenderTexture _nextDrift;

        /// <param name="obstacles">What stands in the water, over all of it (<see cref="WaterObstacles"/>).</param>
        public WaveField(WaveGrid grid, WaterWavesSettings settings, Texture obstacles)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _obstacles = obstacles != null ? obstacles : throw new ArgumentNullException(nameof(obstacles));
            _window = new WaveWindow(grid);
            _shader = Resources.Load<ComputeShader>(ShaderPath);
            if (_shader == null)
            {
                throw new InvalidOperationException($"The wave simulation is missing from Resources/{ShaderPath}.");
            }

            _acrossToWaves = _shader.FindKernel("AcrossToWaves");
            _alongAndStep = _shader.FindKernel("AlongAndStep");
            _acrossToHeights = _shader.FindKernel("AcrossToHeights");
            _settle = _shader.FindKernel("Settle");
            _probe = _shader.FindKernel("Probe");
            _clear = _shader.FindKernel("Clear");
            _state = Cells("Wave state", GraphicsFormat.R32G32_SFloat);
            _spare = Cells("Wave spare", GraphicsFormat.R32G32_SFloat);
            _surface = Cells("Wave surface", GraphicsFormat.R16G16B16A16_SFloat);
            _drift = Cells("Wave drift", GraphicsFormat.R16G16B16A16_SFloat);
            _nextDrift = Cells("Wave drift next", GraphicsFormat.R16G16B16A16_SFloat);
            _splashes = new GraphicsBuffer(GraphicsBuffer.Target.Structured, WaveDisturbances.MaxSplashes, WaveSplash.Bytes);
            _hulls = new GraphicsBuffer(GraphicsBuffer.Target.Structured, WaveDisturbances.MaxHulls, WaveHull.Bytes);
            float[] wind = WindWaves.DeviationsFor(grid, settings.WindWaveHeightMetres, settings.WindWaveLengthMetres);
            _wind = new GraphicsBuffer(GraphicsBuffer.Target.Structured, wind.Length, sizeof(float));
            _wind.SetData(wind);
            Clear();
        }

        /// <summary>Height, slope along x and z, and foam per cell.</summary>
        public RenderTexture Surface => _surface;

        public WaveGrid Grid => _grid;

        /// <param name="viewX">World x of the middle of the view, which the simulated stretch of a long water follows.</param>
        public void Step(WaveDisturbances disturbances, float viewX, float seconds)
        {
            _window.CentreOn(viewX);
            Upload(_splashes, disturbances.Splashes);
            Upload(_hulls, disturbances.Hulls);
            _commands.Clear();
            SetValues(disturbances, Mathf.Min(seconds, LongestStepSeconds));
            Transform(_acrossToWaves, (_state, _spare), (_grid.CellsAcross, _grid.CellsAlong));
            Transform(_alongAndStep, (_spare, _state), (_grid.CellsAlong, _grid.CellsAcross));
            Transform(_acrossToHeights, (_state, _spare), (_grid.CellsAcross, _grid.CellsAlong));
            SettleDisturbances();
            Graphics.ExecuteCommandBuffer(_commands);
            (_drift, _nextDrift) = (_nextDrift, _drift);
            _isFresh = false;
            _moment++;
        }

        /// <summary>Reads the water at <paramref name="count"/> places into <paramref name="heights"/>, right after a step.</summary>
        public void ReadHeights(GraphicsBuffer places, GraphicsBuffer heights, int count)
        {
            _commands.Clear();
            _commands.SetComputeIntParam(_shader, PlaceCount, count);
            _commands.SetComputeTextureParam(_shader, _probe, SurfaceNow, _surface);
            _commands.SetComputeBufferParam(_shader, _probe, Bodies, _hulls);
            _commands.SetComputeBufferParam(_shader, _probe, Places, places);
            _commands.SetComputeBufferParam(_shader, _probe, Heights, heights);
            _commands.DispatchCompute(_shader, _probe, Tiles(count), 1, 1);
            Graphics.ExecuteCommandBuffer(_commands);
        }

        /// <summary>Lets a water sheet show these waves (<c>SimulatedWaves.hlsl</c>).</summary>
        public void ShowOn(MaterialPropertyBlock sheet)
        {
            float shownMetres = _grid.IsWindow ? _grid.LengthMetres : _grid.Water.Width;
            sheet.SetTexture(SheetSurface, _surface);
            sheet.SetTexture(SheetDrift, _drift);
            sheet.SetVector(SheetPlace, new Vector4(_grid.Water.MinX, _grid.Water.MinZ, 1f / _grid.LengthMetres, 1f / _grid.Water.Depth));
            sheet.SetVector(SheetWindow, new Vector4(_grid.Water.MinX + (_window.StartCell * _grid.CellMetresAlong), shownMetres, 1f, _settings.SlopeStrength));
        }

        public static void ShowNoneOn(MaterialPropertyBlock sheet)
        {
            sheet.SetTexture(SheetSurface, Texture2D.blackTexture);
            sheet.SetTexture(SheetDrift, Texture2D.blackTexture);
            sheet.SetVector(SheetWindow, Vector4.zero);
        }

        public void Dispose()
        {
            _commands.Dispose();
            _splashes.Dispose();
            _hulls.Dispose();
            _wind.Dispose();
            foreach (RenderTexture cells in new[] { _state, _spare, _surface, _drift, _nextDrift })
            {
                cells.Release();
                CoreUtils.Destroy(cells);
            }
        }

        private void SetValues(WaveDisturbances disturbances, float seconds)
        {
            _commands.SetComputeIntParam(_shader, CellsAlong, _grid.CellsAlong);
            _commands.SetComputeIntParam(_shader, CellsAcross, _grid.CellsAcross);
            _commands.SetComputeVectorParam(_shader, CellMetres, new Vector2(_grid.CellMetresAlong, _grid.CellMetresAcross));
            _commands.SetComputeVectorParam(_shader, WaterMetres, new Vector2(_grid.Water.Width, _grid.Water.Depth));
            _commands.SetComputeFloatParam(_shader, StepSeconds, seconds);
            _commands.SetComputeFloatParam(_shader, Depth, _settings.DepthMetres);
            _commands.SetComputeFloatParam(_shader, Damping, _settings.DampingPerSecond);
            _commands.SetComputeFloatParam(_shader, RippleDamping, _settings.RippleDampingSquareMetresPerSecond);
            _commands.SetComputeIntParam(_shader, IsWindow, _grid.IsWindow ? 1 : 0);
            _commands.SetComputeIntParam(_shader, StartCell, _window.StartCell);
            _commands.SetComputeIntParam(_shader, PreviousStartCell, _window.PreviousStartCell);
            _commands.SetComputeIntParam(_shader, SplashCount, disturbances.Splashes.Count);
            _commands.SetComputeIntParam(_shader, BodyCount, disturbances.Hulls.Count);
            _commands.SetComputeIntParam(_shader, Moment, _moment);
            _commands.SetComputeIntParam(_shader, IsFresh, _isFresh ? 1 : 0);
            _commands.SetComputeBufferParam(_shader, _alongAndStep, WindDeviations, _wind);
            _commands.SetComputeFloatParam(_shader, FoamSeconds, _settings.FoamSeconds);
            _commands.SetComputeFloatParam(_shader, DuckweedSeconds, _settings.DuckweedClosesSeconds);
        }

        // One group per line of cells.
        private void Transform(int kernel, (RenderTexture From, RenderTexture To) cells, (int Cells, int Count) lines)
        {
            _commands.SetComputeIntParam(_shader, LineCells, lines.Cells);
            _commands.SetComputeIntParam(_shader, LineBits, Mathf.RoundToInt(Mathf.Log(lines.Cells, 2f)));
            _commands.SetComputeTextureParam(_shader, kernel, From, cells.From);
            _commands.SetComputeTextureParam(_shader, kernel, To, cells.To);
            _commands.DispatchCompute(_shader, kernel, lines.Count, 1, 1);
        }

        private void SettleDisturbances()
        {
            _commands.SetComputeTextureParam(_shader, _settle, From, _spare);
            _commands.SetComputeTextureParam(_shader, _settle, To, _state);
            _commands.SetComputeTextureParam(_shader, _settle, DriftFrom, _drift);
            _commands.SetComputeTextureParam(_shader, _settle, DriftTo, _nextDrift);
            _commands.SetComputeTextureParam(_shader, _settle, SurfaceTo, _surface);
            _commands.SetComputeTextureParam(_shader, _settle, Obstacles, _obstacles);
            _commands.SetComputeBufferParam(_shader, _settle, Splashes, _splashes);
            _commands.SetComputeBufferParam(_shader, _settle, Bodies, _hulls);
            _commands.DispatchCompute(_shader, _settle, Tiles(_grid.CellsAlong), Tiles(_grid.CellsAcross), 1);
        }

        // New textures hold anything. The first step then starts with all of the wind's waves, not with flat water.
        private void Clear()
        {
            _commands.Clear();
            ClearInto(_state, _drift);
            ClearInto(_spare, _nextDrift);
            Graphics.ExecuteCommandBuffer(_commands);
            _isFresh = true;
        }

        private void ClearInto(RenderTexture state, RenderTexture drift)
        {
            _commands.SetComputeTextureParam(_shader, _clear, To, state);
            _commands.SetComputeTextureParam(_shader, _clear, DriftTo, drift);
            _commands.SetComputeTextureParam(_shader, _clear, SurfaceTo, _surface);
            _commands.DispatchCompute(_shader, _clear, Tiles(_grid.CellsAlong), Tiles(_grid.CellsAcross), 1);
        }

        private RenderTexture Cells(string name, GraphicsFormat format)
        {
            var cells = new RenderTexture(_grid.CellsAlong, _grid.CellsAcross, 0, format)
            {
                name = name, enableRandomWrite = true, filterMode = FilterMode.Bilinear, wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp
            };
            cells.Create();
            return cells;
        }

        private static void Upload<T>(GraphicsBuffer buffer, List<T> items) where T : struct
        {
            if (items.Count > 0)
            {
                buffer.SetData(items);
            }
        }

        private static int Tiles(int cells)
        {
            return (cells + TileCells - 1) / TileCells;
        }
    }
}
