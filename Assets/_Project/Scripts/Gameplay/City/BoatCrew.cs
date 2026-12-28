using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Boats;
using Stilargo.Gameplay.Animation;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// Those who take the boat on one crossing: brings them down the steps to their seats and up again on the other side,
    /// and lets the one in the middle row.
    /// </summary>
    internal sealed class BoatCrew
    {
        private const float TurnDegreesPerSecond = 420f;

        // The waiting stand round the landing and fall in line over this distance.
        private const float FallInMetres = 1.5f;

        private const float HipsAboveSeatMetres = 0.1f;
        private const float AnkleMetres = 0.1f;
        private const float FeetAheadMetres = 0.42f;
        private const float FeetApartMetres = 0.24f;

        // The hand bone is at the wrist, the oar in the palm.
        private const float PalmMetres = 0.07f;
        private const float Half = 0.5f;

        private readonly Transform _boat;
        private readonly Vector3 _heading;
        private readonly Quaternion _restRotation;
        private readonly float _waterMetres;
        private readonly BoatOars _oars;
        private readonly NavMeshAgent[] _riders;
        private readonly Vector3[] _startOffsets;
        private readonly RiderMotion[] _motions;

        /// <param name="heading">The way it goes, level.</param>
        public BoatCrew(Transform boat, Vector3 heading, IReadOnlyList<NavMeshAgent> riders, float seconds)
        {
            _boat = boat != null ? boat : throw new ArgumentNullException(nameof(boat));
            _heading = heading;
            _restRotation = Quaternion.Euler(0f, boat.eulerAngles.y, 0f);
            _waterMetres = boat.position.y;
            _oars = new BoatOars(boat);
            _riders = riders.ToArray();
            _motions = new RiderMotion[_riders.Length];
            Trip = new BoatTrip(_riders.Length, seconds);
            Vector3 landing = boat.position - (heading * BoatGangway.LandingMetres);
            _startOffsets = _riders.Select(rider => Vector3.ProjectOnPlane(rider.transform.position - landing, Vector3.up)).ToArray();
        }

        public BoatTrip Trip { get; }

        public RiderMotion? MotionOf(NavMeshAgent agent)
        {
            int index = Array.IndexOf(_riders, agent);
            return index < 0 ? (RiderMotion?)null : _motions[index];
        }

        /// <summary>Someone was felled or turned back; their seat stays empty.</summary>
        public void Leave(NavMeshAgent agent)
        {
            int index = Array.IndexOf(_riders, agent);
            if (index >= 0)
            {
                _riders[index] = null;
            }
        }

        /// <param name="seconds">Since the first of them set off; the boat is already where it has to be then.</param>
        public void Move(float seconds)
        {
            var frame = new BoatFrame(_boat.position, _boat.rotation * Quaternion.Inverse(_restRotation), _heading);
            float rowed = Trip.RowedSeconds(seconds);
            OarStroke stroke = OarStroke.At(rowed);
            float oarsOut = Trip.OarsOut(seconds);
            (Vector3 Port, Vector3 Starboard) grips = _oars.Row(frame, stroke, oarsOut);
            for (int index = 0; index < _riders.Length; index++)
            {
                NavMeshAgent rider = _riders[index];
                if (rider == null || !rider.enabled || !rider.isOnOffMeshLink)
                {
                    continue;
                }

                RiderMotion motion = Trip.MotionOf(index, seconds);
                _motions[index] = motion;
                Place(rider, index, frame);
                if (motion.Sitting > 0f)
                {
                    BodyOf(rider).Sit(Seat(motion, frame, (grips, motion.IsRowing ? oarsOut : 0f, stroke)));
                }
            }
        }

        public void GoAshore()
        {
            _oars.Ship();
        }

        private void Place(NavMeshAgent rider, int index, BoatFrame frame)
        {
            RiderMotion motion = _motions[index];

            // On the boat the feet go up and down with it, on the quay they don't.
            bool isAboard = Mathf.Abs(motion.AlongMetres) <= BoatGangway.HullEndMetres;
            Vector3 feet = isAboard
                ? frame.Point(motion.AlongMetres, motion.HeightMetres, 0f)
                : new Vector3(frame.Middle.x, _waterMetres + motion.HeightMetres, frame.Middle.z) + (_heading * motion.AlongMetres);
            feet += _startOffsets[index] * (1f - Mathf.Clamp01((motion.AlongMetres + BoatGangway.LandingMetres) / FallInMetres));
            float fallenOut = Mathf.Clamp01((motion.AlongMetres - BoatGangway.LandingMetres + FallInMetres) / FallInMetres);
            feet += frame.Starboard * ((index - ((_riders.Length - 1) * Half)) * BoatGangway.WaitingApartMetres * fallenOut);

            // Keep the transform on the boat between frames so vision and combat see its current position.
            rider.updatePosition = false;
            Quaternion facing = Quaternion.LookRotation(_heading * motion.Facing);
            rider.transform.SetPositionAndRotation(
                feet + (Vector3.up * rider.baseOffset),
                Quaternion.RotateTowards(rider.transform.rotation, facing, TurnDegreesPerSecond * Time.deltaTime));
        }

        private static SeatedPose Seat(RiderMotion motion, BoatFrame frame, ((Vector3 Port, Vector3 Starboard) Grips, float Holding, OarStroke Stroke) oars)
        {
            float feet = motion.AlongMetres + (motion.Facing * FeetAheadMetres);
            float ankle = BoatGangway.FloorMetres + AnkleMetres;
            float leftSide = -motion.Facing * FeetApartMetres * Half;
            Vector3 forward = frame.Ahead * motion.Facing;
            Vector3 palm = (frame.Up * PalmMetres * Half) - (forward * PalmMetres);
            bool isLookingAhead = motion.Facing > 0;
            return new SeatedPose
            {
                Hips = frame.Point(motion.AlongMetres, BoatGangway.SeatMetres + HipsAboveSeatMetres, 0f),
                Forward = forward,
                LeftFoot = frame.Point(feet, ankle, leftSide),
                RightFoot = frame.Point(feet, ankle, -leftSide),
                LeftHand = (isLookingAhead ? oars.Grips.Port : oars.Grips.Starboard) + palm,
                RightHand = (isLookingAhead ? oars.Grips.Starboard : oars.Grips.Port) + palm,
                LeanDegrees = oars.Stroke.LeanDegrees * oars.Holding,
                Sitting = motion.Sitting,
                Holding = oars.Holding,
            };
        }

        private static SeatedBody BodyOf(NavMeshAgent rider)
        {
            return rider.TryGetComponent(out SeatedBody body) ? body : rider.gameObject.AddComponent<SeatedBody>();
        }
    }
}
