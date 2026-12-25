using Stilargo.Core.Animation;
using Stilargo.Core.Combat;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Units;
using Stilargo.Gameplay.Water;
using UnityEngine;
using Point = System.Numerics.Vector3;

namespace Stilargo.Gameplay.Animation
{
    /// <summary>Samples the posed hand after StrikeView. A released lure survives its thrower.</summary>
    [DefaultExecutionOrder(110)]
    internal sealed class ThrownLure : MonoBehaviour
    {
        private const float Radius = 0.045f;
        private const float FullTurn = 360f;
        private const float MaxStep = 0.04f;
        private const float ScatterSeconds = 0.43f;
        private const int ShardCount = 10;
        private const float FloatingTiltDegrees = 74f;
        private const float FloatingWidthMetres = 0.1f;
        private const float FloatingLengthMetres = 0.31f;
        private StrikeView _source;
        private LureFlight _flight;
        private Mesh _model;
        private Mesh _fragment;
        private Material _material;
        private Transform[] _shards;
        private Vector3 _spinAxis;
        private Quaternion _releaseRotation;
        private float _afterImpact;
        private OpenWater _water;
        private bool _isInWater;

        public static ThrownLure Hold(StrikeView source, LureFlight flight, Material material)
        {
            var root = new GameObject(flight.IsBottle ? "Thrown bottle" : "Thrown pebble");
            var view = root.AddComponent<ThrownLure>();
            view._source = source;
            view._flight = flight;
            view._material = material;
            view._model = flight.IsBottle ? LureMesh.Bottle(root.transform, material) : LureMesh.Pebble(root.transform, material);
            root.transform.position = source.Palm;
            return view;
        }

        /// <summary>What it may fall into; without it a lure only lands on hard ground.</summary>
        public void UseWater(OpenWater water)
        {
            _water = water;
        }

        private void LateUpdate()
        {
            // The water carries it from here on.
            if (_isInWater)
            {
                return;
            }

            if (_flight.HasLanded)
            {
                Scatter();
                return;
            }

            if (!_flight.IsReleased)
            {
                FollowHand();
                return;
            }

            for (float left = Time.deltaTime; left > 0f && !_flight.HasLanded; left -= MaxStep)
            {
                _flight.Advance(Mathf.Min(left, MaxStep), Obstacle);
            }

            transform.position = _flight.Position.ToUnity();
            transform.rotation = Quaternion.AngleAxis(FullTurn * _flight.Progress, _spinAxis) * _releaseRotation;
            if (_flight.HasLanded)
            {
                Impact();
            }
        }

        private void FollowHand()
        {
            if (_source == null || !_source.CanThrow || _source.Gesture.Current != HandAction.Throw)
            {
                Destroy(gameObject);
                return;
            }

            SoldierActions action = _source.Gesture;
            Vector3 palm = _source.Palm;
            float angle = Mathf.Lerp(-45f, 60f, action.Progress / ContactTiming.ThrowRelease);
            transform.SetPositionAndRotation(palm, _source.transform.rotation * Quaternion.Euler(angle, 0f, 0f));
            if (action.Progress < ContactTiming.ThrowRelease)
            {
                return;
            }

            if (!_flight.Release(palm.ToNumerics()))
            {
                Destroy(gameObject);
                return;
            }

            _releaseRotation = transform.rotation;
            _spinAxis = _source.transform.right;
            _source = null;
        }

        private static Point? Obstacle(Point start, Point end)
        {
            Vector3 step = (end - start).ToUnity();
            if (step.sqrMagnitude < Mathf.Epsilon)
            {
                return null;
            }

            float closest = float.PositiveInfinity;
            Point? contact = null;
            foreach (RaycastHit hit in Physics.SphereCastAll(start.ToUnity(), Radius, step.normalized,
                step.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                // Character selection colliders and overlaps at release are not landing surfaces.
                if (hit.distance <= 0f || hit.distance >= closest || hit.collider.GetComponentInParent<CombatUnit>() != null)
                {
                    continue;
                }

                closest = hit.distance;
                contact = hit.point.ToNumerics();
            }

            return contact;
        }

        private void Impact()
        {
            if (_water != null && _flight.IsInWater)
            {
                FallIn();
                return;
            }

            if (!_flight.IsBottle)
            {
                return;
            }

            GetComponent<MeshRenderer>().enabled = false;
            transform.rotation = Quaternion.identity;
            _shards = new Transform[ShardCount];
            var first = new GameObject("Shard");
            _fragment = LureMesh.Shard(first.transform, _material);
            for (int i = 0; i < _shards.Length; i++)
            {
                Transform shard = i == 0 ? first.transform : Instantiate(first.transform);
                shard.SetParent(transform, false);
                shard.localPosition = Vector3.zero;
                _shards[i] = shard;
            }
        }

        // A pebble sinks at once; a bottle lands on its side and floats for a while.
        private void FallIn()
        {
            _isInWater = true;
            if (!_flight.IsBottle)
            {
                Destroy(gameObject);
                return;
            }

            transform.rotation = Quaternion.Euler(FloatingTiltDegrees, transform.eulerAngles.y, 0f);
            _water.SetAdrift(gameObject, new Bounds(Vector3.zero, new Vector3(FloatingWidthMetres, FloatingWidthMetres, FloatingLengthMetres)));
        }

        private void Scatter()
        {
            _afterImpact += Time.deltaTime;
            float fraction = Mathf.Clamp01(_afterImpact / ScatterSeconds);
            if (_flight.IsBottle)
            {
                for (int i = 0; i < _shards.Length; i++)
                {
                    float angle = i * FullTurn / ShardCount;
                    float radius = 0.32f + i % 4 * 0.12f;
                    Vector3 drift = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius * fraction;
                    _shards[i].localPosition = drift + Vector3.up * (0.015f + 1.5f * fraction * (1f - fraction));
                    _shards[i].localRotation = Quaternion.Euler(fraction * FullTurn, angle, 0f);
                    _shards[i].localScale = Vector3.one * (1f - fraction * fraction);
                }
            }
            else
            {
                transform.position = _flight.Position.ToUnity() + Vector3.up * (Radius + 0.55f * fraction * (1f - fraction));
                transform.localScale = Vector3.one * (1f - fraction * fraction);
            }

            if (fraction >= 1f)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (_model != null)
            {
                Destroy(_model);
            }

            if (_fragment != null)
            {
                Destroy(_fragment);
            }
        }
    }
}
