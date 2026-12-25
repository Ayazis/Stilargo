using System;
using System.Collections.Generic;
using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// A loose flock of dark birds that circles slowly over the town, a little above the roofs, and drifts along with the
    /// camera. They glide more than they flap.
    /// </summary>
    public sealed class BirdFlock : MonoBehaviour
    {
        private const float WingMetres = 0.55f;
        private const float SpreadMetres = 7f;
        private const float SpreadUpMetres = 2.5f;
        private const float FlapsPerSecond = 2.8f;
        private const float FlapDegrees = 32f;
        private const float GlideDegrees = 9f;
        private const float GlideCycleSeconds = 5.5f;
        private const float FollowSeconds = 25f;
        private const float BankDegrees = 14f;
        private const int Seed = 61;

        private readonly List<Bird> _birds = new List<Bird>();
        private AirLifeSettings _settings;
        private Camera _camera;
        private Vector3 _middle;
        private float _angle;

        public void Construct(Camera view, AirLifeSettings settings, Material feathers)
        {
            _camera = view != null ? view : throw new ArgumentNullException(nameof(view));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Mesh wing = SmallShapes.Wing();
            var random = new System.Random(Seed);
            for (int index = 0; index < settings.Birds; index++)
            {
                _birds.Add(new Bird(transform, (wing, feathers), random));
            }

            _middle = GroundView.MiddleOf(view);
        }

        private void Update()
        {
            _middle = Vector3.Lerp(_middle, GroundView.MiddleOf(_camera), 1f - Mathf.Exp(-Time.deltaTime / FollowSeconds));
            _angle += _settings.BirdMetresPerSecond / _settings.BirdCircleMetres * Time.deltaTime;
            foreach (Bird bird in _birds)
            {
                bird.Fly(_middle + (Vector3.up * _settings.BirdHeightMetres), _settings.BirdCircleMetres, _angle);
            }
        }

        private sealed class Bird
        {
            private readonly Transform _body;
            private readonly Transform _left;
            private readonly Transform _right;
            private readonly Vector3 _place;
            private readonly float _phase;

            public Bird(Transform flock, (Mesh Wing, Material Feathers) look, System.Random random)
            {
                float Any(float reach) => (((float)random.NextDouble() * 2f) - 1f) * reach;
                _place = new Vector3(Any(SpreadMetres), Any(SpreadUpMetres), Any(SpreadMetres));
                _phase = (float)random.NextDouble() * GlideCycleSeconds;
                _body = new GameObject("Bird").transform;
                _body.SetParent(flock, false);
                _right = CreateWing(look, 1f);
                _left = CreateWing(look, -1f);
            }

            public void Fly(Vector3 middle, float circleMetres, float angle)
            {
                // Each bird is a little ahead or behind, and wanders about its place in the flock.
                float own = angle + (_place.z / circleMetres);
                float reach = circleMetres + _place.x + Mathf.Sin((Time.time * 0.31f) + _phase);
                _body.position = middle + new Vector3(Mathf.Cos(own) * reach, _place.y + Mathf.Sin((Time.time * 0.47f) + _phase), Mathf.Sin(own) * reach);
                _body.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(own), 0f, Mathf.Cos(own))) * Quaternion.Euler(0f, 0f, BankDegrees);

                float share = Mathf.Repeat(Time.time + _phase, GlideCycleSeconds) / GlideCycleSeconds;
                float lift = share < 0.4f ? Mathf.Sin(Time.time * FlapsPerSecond * Mathf.PI * 2f) * FlapDegrees : GlideDegrees;
                _right.localRotation = Quaternion.Euler(0f, 0f, lift);
                _left.localRotation = Quaternion.Euler(0f, 0f, -lift);
            }

            private Transform CreateWing((Mesh Wing, Material Feathers) look, float side)
            {
                var wing = new GameObject("Wing");
                wing.transform.SetParent(_body, false);
                wing.transform.localScale = new Vector3(side * WingMetres, WingMetres, WingMetres);
                wing.AddComponent<MeshFilter>().sharedMesh = look.Wing;
                MeshRenderer renderer = wing.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = look.Feathers;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                return wing.transform;
            }
        }
    }
}
