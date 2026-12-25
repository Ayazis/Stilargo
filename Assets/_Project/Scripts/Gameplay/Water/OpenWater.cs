using System;
using System.Collections.Generic;
using Stilargo.Core.Rendering;
using Stilargo.Core.Water;
using Stilargo.Gameplay.Units;
using UnityEngine;
using Point = System.Numerics.Vector3;

namespace Stilargo.Gameplay.Water
{
    /// <summary>All open water in the town. Runs its waves after everything that moves has moved, before it is drawn.</summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class OpenWater : MonoBehaviour, IOpenWater
    {
        // After the camera rig and everything that sails, or waves and reflections would trail one frame behind.
        private const int ExecutionOrder = 1000;

        private readonly List<WaterBody> _waters = new List<WaterBody>();
        private readonly System.Random _random = new System.Random();
        private GraphicsOptions _graphics;
        private WaterWavesSettings _settings;
        private WaterSpray _spray;
        private Camera _viewer;
        private WaterQuality _quality;

        /// <summary>Something fell in, where and what.</summary>
        public event Action<Point, SplashKind> Splashed;

        /// <summary>The stretches of water, for whoever fills them.</summary>
        internal IReadOnlyList<WaterBody> Waters => _waters;

        public void Construct(GraphicsOptions graphics, WaterWavesSettings settings, (Camera Viewer, WaterSpray Spray) view)
        {
            _graphics = graphics ?? throw new ArgumentNullException(nameof(graphics));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _viewer = view.Viewer != null ? view.Viewer : throw new ArgumentNullException(nameof(view));
            _spray = view.Spray != null ? view.Spray : throw new ArgumentNullException(nameof(view));
            _quality = Supported(graphics.Choices.Quality.Water);
            Subscribe();
        }

        internal void Add(WaterBody water)
        {
            _waters.Add(water ?? throw new ArgumentNullException(nameof(water)));
            water.Use(_quality);
        }

        public bool TryHit(Point origin, Point direction, out Point point)
        {
            var ray = new Ray(origin.ToUnity(), direction.ToUnity());
            float nearest = float.PositiveInfinity;
            foreach (WaterBody water in _waters)
            {
                if (water.TryHit(ray, out float distance))
                {
                    nearest = Mathf.Min(nearest, distance);
                }
            }

            bool isHit = !float.IsPositiveInfinity(nearest);
            point = isHit ? ray.GetPoint(nearest).ToNumerics() : default;
            return isHit;
        }

        public bool IsWaterAt(Point point)
        {
            return WaterAt(point.ToUnity()) != null;
        }

        public void Splash(Point point, SplashKind kind)
        {
            WaterBody water = WaterAt(point.ToUnity());
            if (water == null)
            {
                throw new ArgumentException($"There is no water at {point}.", nameof(point));
            }

            SplashSettings splash = _settings.SplashOf(kind);
            IReadOnlyList<SprayDroplet> spray = SprayPlan.For(splash, _random);
            var surface = new Vector3(point.X, water.LevelMetres, point.Z);
            water.Splash(surface, splash, spray);
            _spray.Throw(surface, splash, spray);
            Splashed?.Invoke(surface.ToNumerics(), kind);
        }

        /// <summary>Lets something that just fell in float until it sinks, which destroys it. Without waves it sinks at once.</summary>
        public void SetAdrift(GameObject thing, Bounds hull)
        {
            WaterBody water = WaterAt(thing.transform.position);
            if (water == null || _quality == WaterQuality.Basic)
            {
                Destroy(thing);
                return;
            }

            FloatingBody body = thing.AddComponent<FloatingBody>();
            body.Construct(hull, _settings.Bottles);
            body.SetAdrift(water.Area, _settings.BottleFloatsSeconds);
            water.Launch(body);
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            if (_graphics != null)
            {
                _graphics.Changed -= OnGraphicsChanged;
            }
        }

        private void LateUpdate()
        {
            if (_viewer == null)
            {
                return;
            }

            foreach (WaterBody water in _waters)
            {
                water.Tick(_viewer, Time.deltaTime);
            }

            MirrorTown();
        }

        // The town is drawn once, for the water nearest to where the player looks; other water in view shows the same.
        private void MirrorTown()
        {
            WaterBody nearest = null;
            foreach (WaterBody water in _waters)
            {
                if (water.IsInView && (nearest == null || water.DistanceToView(_viewer) < nearest.DistanceToView(_viewer)))
                {
                    nearest = water;
                }
            }

            nearest?.Sheet.DrawPicture();
            foreach (WaterBody water in _waters)
            {
                if (water == nearest)
                {
                    continue;
                }

                water.Sheet.StopDrawing();
                if (water.IsInView)
                {
                    water.Sheet.BorrowPicture(nearest.Sheet);
                }
            }
        }

        private void OnDestroy()
        {
            foreach (WaterBody water in _waters)
            {
                water.Dispose();
            }
        }

        // Construct runs after OnEnable when the component is added at runtime, so both subscribe; the removal first
        // keeps it to one subscription.
        private void Subscribe()
        {
            if (_graphics == null)
            {
                return;
            }

            _graphics.Changed -= OnGraphicsChanged;
            _graphics.Changed += OnGraphicsChanged;
        }

        private void OnGraphicsChanged()
        {
            WaterQuality quality = Supported(_graphics.Choices.Quality.Water);
            if (quality == _quality)
            {
                return;
            }

            _quality = quality;
            foreach (WaterBody water in _waters)
            {
                water.Use(quality);
            }
        }

        private static WaterQuality Supported(WaterQuality chosen)
        {
            return SystemInfo.supportsComputeShaders ? chosen : WaterQuality.Basic;
        }

        private WaterBody WaterAt(Vector3 point)
        {
            return _waters.Find(water => water.Contains(point));
        }
    }
}
