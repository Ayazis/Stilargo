using System;
using System.Collections.Generic;
using Stilargo.Core.Fog;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Fog
{
    /// <summary>
    /// Paints the visibility grid into a texture that a full-screen pass lays over the rendered frame. Unseen cells
    /// are black (nothing shows, not even the map), explored cells out of view are in shadow (the map shows dimmed,
    /// units there are hidden by <see cref="FogHideable"/>), visible cells are clear. The land past the edge
    /// of the map is black whether the fog is on or off: the fog is about ground that can be explored. The sky shows while it is off. The pass softens the edges between cells and fades from the previous fog state to the newest one between refreshes.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class FogOverlay : MonoBehaviour
    {
        /// <summary>
        /// After the default-order scripts, so the start house's cutaway has chosen its floor before the fog is drawn.
        /// Otherwise the first frame shows the start room as unseen, and it stays up for as long as that frame lasts:
        /// over a second while loading, or until the window gets focus.
        /// </summary>
        public const int ExecutionOrder = 100;

        private static readonly int FogMapWorldSizeId = Shader.PropertyToID("_FogMapWorldSize");
        private static readonly int OutsideColorId = Shader.PropertyToID("_OutsideColor");
        private static readonly int SkyColorId = Shader.PropertyToID("_SkyColor");
        private static readonly int FogBlendId = Shader.PropertyToID("_FogBlend");
        private static readonly int EdgeSoftnessId = Shader.PropertyToID("_EdgeSoftnessMetres");

        // Near-black rather than pure black, so the edge of the explored map reads as night, not a hole.
        [SerializeField] private Color32 _unseenColor = new Color32(5, 5, 6, 255);
        [SerializeField] private Color32 _shadowColor = new Color32(8, 8, 12, 165);
        [SerializeField] private Color32 _visibleColor = new Color32(8, 8, 12, 0);
        [SerializeField] private Color32 _outsideColor = new Color32(5, 5, 6, 255);
        [SerializeField] private Material _screenMaterial;

        private readonly List<InteriorFogMap> _interiors = new List<InteriorFogMap>();
        private CustomPassVolume _volume;
        private Material _material;
        private IFogView _grid;
        private FogFade _fade;
        private SoftFogMap _map;
        private Color32[] _pixels;
        private VisibilityState[] _states;
        private Color32[] _colorByState;
        private (int Version, bool IsFogOn) _painted;

        public void Construct(IFogView grid, VisionSettings vision)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            if (_grid != null)
            {
                throw new InvalidOperationException($"{nameof(FogOverlay)} is already constructed.");
            }

            if (_screenMaterial == null)
            {
                throw new InvalidOperationException($"{nameof(FogOverlay)} needs its screen material assigned.");
            }

            _grid = grid;
            _fade = new FogFade(vision.FogRefreshIntervalSeconds);
            _pixels = new Color32[_grid.Width * _grid.Height];
            _states = new VisibilityState[_pixels.Length];
            CreatePalette();
            CreateScreenPass(vision.FogEdgeSoftnessMetres);
            _map = new SoftFogMap(_material, new Vector2Int(_grid.Width, _grid.Height));
            if (isActiveAndEnabled)
            {
                _grid.Refreshed += RepaintIfChanged;
            }

            Repaint();
        }

        /// <summary>Shows the fog inside a house while its cutaway is open; call once per house, the start house first.</summary>
        public void ShowInterior(InteriorFog fog, Interiors.StartHouse house)
        {
            if (_interiors.Count >= InteriorFogMap.SlotCount)
            {
                throw new InvalidOperationException($"The fog shader shows {InteriorFogMap.SlotCount} houses from the inside; give it another slot first.");
            }

            _interiors.Add(new InteriorFogMap(fog, house, (_colorByState, _interiors.Count)));
        }

        /// <summary>For looking at things that lie past the edge of the map, which is black otherwise.</summary>
        public void ShowOutside()
        {
            if (_material == null)
            {
                throw new InvalidOperationException($"{nameof(FogOverlay)} used before {nameof(Construct)}.");
            }

            _material.SetColor(OutsideColorId, _visibleColor);
        }

        /// <summary>Draws something on top of the fog, so the fog doesn't hide it.</summary>
        public void DrawOver(CustomPass pass)
        {
            if (_volume == null)
            {
                throw new InvalidOperationException($"{nameof(FogOverlay)} used before {nameof(Construct)}.");
            }

            _volume.customPasses.Add(pass ?? throw new ArgumentNullException(nameof(pass)));
        }

        /// <summary>The start house's indoor fog at a point, for the log; see <see cref="StartFogLog"/>.</summary>
        public string DescribeInteriorAt(WorldPoint point)
        {
            if (_interiors.Count == 0)
            {
                throw new InvalidOperationException($"Call {nameof(ShowInterior)} before describing the indoor fog.");
            }

            return $"{_interiors[0].DescribeAt(point, _material)}, blend {_material.GetFloat(FogBlendId)}, "
                + $"fog on {_grid.IsFogEnabled}";
        }

        private void LateUpdate()
        {
            foreach (InteriorFogMap interior in _interiors)
            {
                interior.UpdateFloor(_material, _grid);
            }
        }

        private void OnEnable()
        {
            if (_grid == null)
            {
                return;
            }

            _grid.Refreshed += RepaintIfChanged;
            Repaint();
        }

        private void Update()
        {
            if (_material == null)
            {
                return;
            }

            if (!_map.IsIntact)
            {
                Repaint();
            }

            _material.SetFloat(FogBlendId, _fade.FractionAt(Time.timeAsDouble));
        }

        private void OnDisable()
        {
            if (_grid == null)
            {
                return;
            }

            _grid.Refreshed -= RepaintIfChanged;
        }

        private void OnDestroy()
        {
            foreach (InteriorFogMap interior in _interiors)
            {
                interior.Dispose();
            }

            if (_material != null)
            {
                _map.Dispose();
                Destroy(_material);
            }
        }

        // Indexed by state, so a repaint looks each cell's colour up instead of branching on it.
        private void CreatePalette()
        {
            _colorByState = new Color32[Enum.GetValues(typeof(VisibilityState)).Length];
            _colorByState[(int)VisibilityState.Unseen] = _unseenColor;
            _colorByState[(int)VisibilityState.Explored] = _shadowColor;
            _colorByState[(int)VisibilityState.Visible] = _visibleColor;
        }

        // After post processing, so auto exposure and tonemapping can't lift the black back to grey.
        private void CreateScreenPass(float edgeSoftnessMetres)
        {
            _material = new Material(_screenMaterial);
            _material.SetFloat(EdgeSoftnessId, edgeSoftnessMetres);
            _material.SetColor(OutsideColorId, _outsideColor);
            _material.SetVector(FogMapWorldSizeId, new Vector4(_grid.Width * _grid.CellSize, _grid.Height * _grid.CellSize, 0f, 0f));

            _volume = gameObject.AddComponent<CustomPassVolume>();
            _volume.isGlobal = true;
            _volume.injectionPoint = CustomPassInjectionPoint.AfterPostProcess;
            _volume.customPasses.Add(new FullScreenCustomPass
            {
                name = "Fog of war",
                fullscreenPassMaterial = _material,
                fetchColorBuffer = false
            });
        }

        // While nobody moves, every refresh shows the same.
        private void RepaintIfChanged()
        {
            if (_painted != (_grid.Version, _grid.IsFogEnabled))
            {
                Repaint();
            }
        }

        private void Repaint()
        {
            _painted = (_grid.Version, _grid.IsFogEnabled);
            foreach (InteriorFogMap interior in _interiors)
            {
                interior.Repaint(_material);
            }

            _grid.CopyStatesTo(_states);
            for (int i = 0; i < _states.Length; i++)
            {
                _pixels[i] = _colorByState[(int)_states[i]];
            }

            _map.Show(_pixels);
            double now = Time.timeAsDouble;
            _fade.Restart(now);
            _material.SetFloat(FogBlendId, _fade.FractionAt(now));
            _material.SetColor(SkyColorId, _grid.IsFogEnabled ? (Color)_outsideColor : _visibleColor);
        }
    }
}
