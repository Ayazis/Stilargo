using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using Stilargo.Core.Rendering;
using Stilargo.Core.Water;
using Stilargo.Gameplay.Rendering;
using UnityEngine;

namespace Stilargo.Gameplay.Water
{
    /// <summary>
    /// One stretch of open water, the canal or a pond: its sheet, what floats and stands in it and, from
    /// <see cref="WaterQuality.High"/> on, its simulated waves. Those run only while the water is in view and moving.
    /// </summary>
    internal sealed class WaterBody : IDisposable
    {
        private const float SurfaceToleranceMetres = 0.2f;
        private const float DropRadiusMetres = 0.1f;
        private const float DropDepthMetres = 0.025f;
        private const float LeastRadiusCells = 1.6f;
        private const float FurthestLookMetres = 40f;
        private const float LeastLookDown = 0.05f;

        // Waves out of view are frozen; after this long nobody remembers them.
        private const float ForgottenSeconds = 4f;

        private readonly GroundRect _area;
        private readonly float _levelMetres;
        private readonly WaterMirror _sheet;
        private readonly WaterWavesSettings _settings;
        private readonly WaterObstacles _obstacles;
        private readonly WaveRest _rest;
        private readonly WaveDisturbances _disturbances = new WaveDisturbances();
        private readonly List<FloatingBody> _afloat = new List<FloatingBody>();
        private readonly List<(float Seconds, WaveSplash Splash)> _falling = new List<(float, WaveSplash)>();
        private readonly GameObject _stillSurface;
        private WaveField _waves;
        private WaveProbes _probes;
        private float _unseenSeconds;

        /// <param name="sheet">The mirroring sheet, which also shows the waves.</param>
        /// <param name="stillSurface">What basic water shows instead of the sheet; null for the sheet itself, lying flat.</param>
        public WaterBody(GroundRect area, WaterMirror sheet, GameObject stillSurface, WaterWavesSettings settings)
        {
            _area = area;
            _sheet = sheet != null ? sheet : throw new ArgumentNullException(nameof(sheet));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _levelMetres = sheet.transform.position.y;
            _stillSurface = stillSurface;
            _obstacles = new WaterObstacles(area, _levelMetres);
            _rest = new WaveRest(settings);
        }

        public float LevelMetres => _levelMetres;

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
            RemoveSunk();
            LetFall(seconds);
            if (_waves == null || seconds <= 0f || !IsWatched(seconds))
            {
                _disturbances.Clear();
                return;
            }

            foreach (FloatingBody body in _afloat)
            {
                body.Float(seconds);
                _disturbances.TryAdd(body.HullIn(_area));
            }

            if (_disturbances.IsAny)
            {
                _rest.Disturb();
            }

            _rest.Tick(seconds);
            if (!_rest.IsCalm)
            {
                _waves.Step(_disturbances, LookedAtX(viewer), seconds);
                _probes.Ask(_waves, _afloat);
                _sheet.Show(_waves);
            }

            _disturbances.Clear();
        }

        public void Dispose()
        {
            StopWaves();
            _obstacles.Dispose();
        }

        // Seen again after a while, the water has long settled.
        private bool IsWatched(float seconds)
        {
            if (!_sheet.IsInView)
            {
                _unseenSeconds += seconds;
                return false;
            }

            if (_unseenSeconds > ForgottenSeconds)
            {
                _waves.Calm();
            }

            _unseenSeconds = 0f;
            return true;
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

        private float LookedAtX(Camera viewer)
        {
            Vector3 eye = viewer.transform.position;
            Vector3 look = viewer.transform.forward;
            float distance = look.y < -LeastLookDown ? (_levelMetres - eye.y) / look.y : FurthestLookMetres;
            return eye.x + (look.x * Mathf.Clamp(distance, 0f, FurthestLookMetres));
        }

        private void StopWaves()
        {
            _sheet.Show(null);
            _probes?.Dispose();
            _probes = null;
            _waves?.Dispose();
            _waves = null;
        }
    }
}
