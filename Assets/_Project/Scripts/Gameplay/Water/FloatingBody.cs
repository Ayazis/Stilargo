using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using Stilargo.Core.Water;
using Unity.Collections;
using UnityEngine;

namespace Stilargo.Gameplay.Water
{
    /// <summary>
    /// Something afloat, such as a boat: it rises, pitches and rolls with the water round it and presses its own shape
    /// into it, so it makes waves too. Whoever sails it only sets where it is; the <see cref="WaterBody"/> it floats in
    /// moves it up and down.
    /// </summary>
    public sealed class FloatingBody : MonoBehaviour
    {
        /// <summary>Bow, stern, port and starboard.</summary>
        internal const int PlaceCount = 4;

        private const float ProbeShare = 0.85f;
        private const float DeepestDraughtShare = 2.5f;
        private const float Half = 0.5f;

        // Smaller outlines would slip between the simulated cells.
        private const float LeastHalfSizeMetres = 0.13f;

        private const float SinkMetresPerSecond = 0.12f;
        private const float OutOfSightMetres = 0.5f;

        // Two slow swells that don't keep time with each other, so no two boats rock alike.
        private const float FirstSwellRadiansPerSecond = 1.05f;
        private const float SecondSwellRadiansPerSecond = 1.62f;
        private const float SwellRadiansPerMetre = 0.9f;

        private readonly Vector4[] _felt = new Vector4[PlaceCount];
        private Floater _floater;
        private Drifter _drifter;
        private Vector2 _halfSize;
        private Vector3 _bowInModel;
        private Quaternion _restRotation;
        private float _restHeight;
        private float _draughtMetres;
        private float _swellMetres;
        private float _waterMetres;
        private float _secondsLeft = float.PositiveInfinity;

        /// <summary>It has gone under and is no longer part of the water.</summary>
        internal bool IsSunk { get; private set; }

        /// <param name="hull">The outline at the waterline, in the model's own space.</param>
        public void Construct(Bounds hull, FloatSettings settings, float idleSwellMetres)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            bool isLongAlongX = hull.size.x >= hull.size.z;
            _bowInModel = isLongAlongX ? Vector3.right : Vector3.forward;
            _halfSize = (isLongAlongX ? new Vector2(hull.size.x, hull.size.z) : new Vector2(hull.size.z, hull.size.x)) * Half;
            _halfSize = Vector2.Max(_halfSize, Vector2.one * LeastHalfSizeMetres);
            _floater = settings.NewFloater();
            _draughtMetres = settings.DraughtMetres;
            _swellMetres = idleSwellMetres;
            _restRotation = transform.rotation;
            _restHeight = transform.position.y;
        }

        /// <summary>Lets it drift on the waves for a while and then sink.</summary>
        internal void SetAdrift(GroundRect water, float seconds)
        {
            Vector3 place = transform.position;
            _drifter = new Drifter(water, new System.Numerics.Vector2(place.x, place.z));
            _secondsLeft = seconds;
        }

        internal WaveHull HullIn(GroundRect water)
        {
            // Pressed deeper than it lies at rest it pushes harder, so its rocking makes rings.
            float draught = Mathf.Clamp(_draughtMetres + _waterMetres - _floater.HeaveMetres, 0f, _draughtMetres * DeepestDraughtShare);
            return new WaveHull(PlaceIn(water, Vector2.zero), Bow(), (_halfSize, draught));
        }

        internal void AddPlaces(List<Vector2> places, GroundRect water)
        {
            float along = _halfSize.x * ProbeShare;
            float across = _halfSize.y * ProbeShare;
            places.Add(PlaceIn(water, new Vector2(along, 0f)));
            places.Add(PlaceIn(water, new Vector2(-along, 0f)));
            places.Add(PlaceIn(water, new Vector2(0f, across)));
            places.Add(PlaceIn(water, new Vector2(0f, -across)));
        }

        internal void Feel(NativeArray<Vector4> water)
        {
            water.CopyTo(_felt);
        }

        /// <summary>Back to how it was placed, for water that isn't simulated.</summary>
        internal void LieStill()
        {
            Array.Clear(_felt, 0, _felt.Length);
            transform.SetPositionAndRotation(new Vector3(transform.position.x, _restHeight, transform.position.z), _restRotation);
        }

        internal void Float(float seconds)
        {
            Vector2 half = _halfSize * ProbeShare;
            var hull = new HullWater(
                (HeightAt(0, half.x), HeightAt(1, -half.x)),
                (HeightAt(2, half.y), HeightAt(3, -half.y)),
                (half.x * 2f, half.y * 2f));
            _waterMetres = hull.LevelMetres;
            _floater.Tick(hull, seconds);
            Drift(seconds);
            Pose();
        }

        private void Drift(float seconds)
        {
            if (_drifter == null)
            {
                return;
            }

            Vector4 slopes = (_felt[0] + _felt[1] + _felt[2] + _felt[3]) / PlaceCount;
            _drifter.Tick(new System.Numerics.Vector2(slopes.y, slopes.z), seconds);
            transform.position = new Vector3(_drifter.Place.X, transform.position.y, _drifter.Place.Y);
            _secondsLeft -= seconds;
            if (_secondsLeft < 0f)
            {
                Sink(seconds);
            }
        }

        private void Sink(float seconds)
        {
            _restHeight -= SinkMetresPerSecond * seconds;
            IsSunk = -_secondsLeft * SinkMetresPerSecond > OutOfSightMetres;
        }

        private void Pose()
        {
            Vector2 bow = Bow();
            var forward = new Vector3(bow.x, 0f, bow.y);
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            // Unity turns clockwise seen along the axis, which would lower the bow and the port side.
            Quaternion tilt = Quaternion.AngleAxis(-_floater.PitchDegrees, right) * Quaternion.AngleAxis(-_floater.RollDegrees, forward);
            Vector3 place = transform.position;
            transform.SetPositionAndRotation(new Vector3(place.x, _restHeight + _floater.HeaveMetres, place.z), tilt * _restRotation);
        }

        private float HeightAt(int side, float metresFromMiddle)
        {
            Vector3 place = transform.position;
            float phase = ((place.x + place.z) * SwellRadiansPerMetre) + (metresFromMiddle * SwellRadiansPerMetre) + side;
            float swell = Mathf.Sin((Time.time * FirstSwellRadiansPerSecond) + phase) + Mathf.Sin((Time.time * SecondSwellRadiansPerSecond) - phase);
            return _felt[side].x + (swell * Half * _swellMetres);
        }

        // From above, port is to the left of the bow.
        private Vector2 PlaceIn(GroundRect water, Vector2 fromMiddle)
        {
            Vector2 bow = Bow();
            var port = new Vector2(-bow.y, bow.x);
            Vector3 middle = transform.position;
            return new Vector2(middle.x - water.MinX, middle.z - water.MinZ) + (bow * fromMiddle.x) + (port * fromMiddle.y);
        }

        private Vector2 Bow()
        {
            Vector3 bow = _restRotation * _bowInModel;
            return new Vector2(bow.x, bow.z).normalized;
        }
    }
}
