using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using Stilargo.Core.Fog;
using Stilargo.Core.Rendering;
using Stilargo.Core.Water;
using Stilargo.Gameplay.Rendering;
using UnityEngine;

namespace Stilargo.Gameplay.Water
{
    /// <summary>
    /// One stretch of open water, the canal or a pond: its sheet, what floats and stands in it and, from
    /// <see cref="WaterQuality.High"/> on, its simulated waves. Those run only while the water is in view; out of it they
    /// freeze.
    /// </summary>
    internal sealed class WaterBody : IDisposable
    {
        private const float SurfaceToleranceMetres = 0.2f;
        private const float DropRadiusMetres = 0.1f;
        private const float DropDepthMetres = 0.025f;
        private const float LeastRadiusCells = 1.6f;
        private const float FurthestLookMetres = 40f;
        private const float LeastLookDown = 0.05f;

        private readonly GroundRect _area;
        private readonly float _levelMetres;
        private readonly WaterMirror _sheet;
        private readonly WaterWavesSettings _settings;
        private readonly WaterObstacles _obstacles;
        private readonly WaveDisturbances _disturbances = new WaveDisturbances();
        private readonly List<FloatingBody> _afloat = new List<FloatingBody>();
        private readonly List<(float Seconds, WaveSplash Splash)> _falling = new List<(float, WaveSplash)>();
        private readonly GameObject _stillSurface;
        private readonly ShownWater _shown;
        private WaveField _waves;
        private WaveProbes _probes;

        /// <param name="look">The mirroring sheet, which also shows the waves, and what basic water shows instead of it; null for the sheet itself, lying flat.</param>
        /// <param name="fog">The fog of war on screen: water under unexplored fog counts as out of view.</param>
        public WaterBody(GroundRect area, (WaterMirror Mirror, GameObject StillSurface) look, WaterWavesSettings settings, IFogView fog)
        {
            _area = area;
            _sheet = look.Mirror != null ? look.Mirror : throw new ArgumentNullException(nameof(look));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _levelMetres = _sheet.transform.position.y;
            _stillSurface = look.StillSurface;
            _shown = new ShownWater(fog, area, _levelMetres);
            _obstacles = new WaterObstacles(area, _levelMetres);
        }

        public float LevelMetres => _levelMetres;

        public WaterMirror Sheet => _sheet;

        /// <summary>Whether some of it was in the viewer's picture at the last <see cref="Tick"/>.</summary>
        public bool IsInView { get; private set; }

        public GroundRect Area => _area;

        /// <summary>Maps what stands in the water, so waves break on it.</summary>
        public int StandIn(IEnumerable<MeshRenderer> objects)
        {
            return _obstacles.Draw(objects);
        }

        public void Launch(FloatingBody body)
        {
            _afloat.Add(body);
        }

        public bool Contains(Vector3 point)
        {
            return _area.Contains(point.x, point.z) && point.y <= _levelMetres + SurfaceToleranceMetres;
        }

        public bool TryHit(Ray ray, out float distance)
        {
            var surface = new Plane(Vector3.up, Vector3.up * _levelMetres);
            if (!surface.Raycast(ray, out distance))
            {
                return false;
            }

            Vector3 point = ray.GetPoint(distance);
            return _area.Contains(point.x, point.z);
        }

        public void Use(WaterQuality quality)
        {
            _sheet.Show(null);
            StopWaves();
            bool isSimulated = quality != WaterQuality.Basic;
            _sheet.gameObject.SetActive(isSimulated || _stillSurface == null);
            if (_stillSurface != null)
            {
                _stillSurface.SetActive(!isSimulated);
            }

            if (isSimulated)
            {
                var grid = new WaveGrid(_area, _settings.CellMetresFor(quality), _settings.WindowMetres);
                _waves = new WaveField(grid, _settings, _obstacles.Map);
                _probes = new WaveProbes();
                return;
            }

            foreach (FloatingBody body in _afloat)
            {
                body.LieStill();
            }
        }

        /// <summary>Punches a hole into the surface and lets the drops it threw up rain back in.</summary>
        public void Splash(Vector3 point, SplashSettings splash, IReadOnlyList<SprayDroplet> spray)
        {
            Vector2 place = PlaceOf(point);
            _falling.Add((0f, Hole(place, splash.RadiusMetres, splash.DepthMetres)));
            foreach (SprayDroplet drop in spray)
            {
                Vector2 landing = place + new Vector2(drop.Reach.X, drop.Reach.Y);
                _falling.Add((drop.FallSeconds, Hole(landing, DropRadiusMetres, DropDepthMetres)));
            }
        }

        public void Tick(Camera viewer, float seconds)
        {
            IsInView = _sheet.IsInView() && _shown.IsInView(viewer);
            RemoveSunk();
            LetFall(seconds);
            if (_waves == null || seconds <= 0f || !IsInView)
            {
                _disturbances.Clear();
                return;
            }

            foreach (FloatingBody body in _afloat)
            {
                body.Float(seconds);
                _disturbances.TryAdd(body.HullIn(_area));
            }

            _waves.Step(_disturbances, LookedAt(viewer).x, seconds);
            _probes.Ask(_waves, _afloat);
            _sheet.Show(_waves);
            _disturbances.Clear();
        }

        public void Dispose()
        {
            StopWaves();
            _obstacles.Dispose();
        }

        private void LetFall(float seconds)
        {
            for (int index = _falling.Count - 1; index >= 0; index--)
            {
                (float left, WaveSplash splash) = _falling[index];
                if (left > 0f)
                {
                    _falling[index] = (left - seconds, splash);
                    continue;
                }

                _disturbances.Add(splash);
                _falling.RemoveAt(index);
            }
        }

        private void RemoveSunk()
        {
            for (int index = _afloat.Count - 1; index >= 0; index--)
            {
                FloatingBody body = _afloat[index];
                if (body != null && !body.IsSunk)
                {
                    continue;
                }

                _afloat.RemoveAt(index);
                if (body != null)
                {
                    UnityEngine.Object.Destroy(body.gameObject);
                }
            }
        }

        private WaveSplash Hole(Vector2 place, float radiusMetres, float depthMetres)
        {
            float leastRadius = _waves == null ? 0f : Mathf.Max(_waves.Grid.CellMetresAlong, _waves.Grid.CellMetresAcross) * LeastRadiusCells;
            return new WaveSplash(place, Mathf.Max(radiusMetres, leastRadius), depthMetres);
        }

        private Vector2 PlaceOf(Vector3 point)
        {
            return new Vector2(point.x - _area.MinX, point.z - _area.MinZ);
        }

        /// <summary>How far the water lies from where the viewer looks; 0 when it looks at the water.</summary>
        public float DistanceToView(Camera viewer)
        {
            Vector2 look = LookedAt(viewer);
            var nearest = new Vector2(Mathf.Clamp(look.x, _area.MinX, _area.MaxX), Mathf.Clamp(look.y, _area.MinZ, _area.MaxZ));
            return Vector2.Distance(look, nearest);
        }

        // World x and z where the middle of the picture meets the water's level, or some way ahead when it never does.
        private Vector2 LookedAt(Camera viewer)
        {
            Vector3 eye = viewer.transform.position;
            Vector3 look = viewer.transform.forward;
            float distance = look.y < -LeastLookDown ? (_levelMetres - eye.y) / look.y : FurthestLookMetres;
            Vector3 point = eye + (look * Mathf.Clamp(distance, 0f, FurthestLookMetres));
            return new Vector2(point.x, point.z);
        }

        private void StopWaves()
        {
            _probes?.Dispose();
            _probes = null;
            _waves?.Dispose();
            _waves = null;
        }
    }
}
