using System;
using Stilargo.Core.Audio;
using Stilargo.Core.Combat;
using Stilargo.Core.Sound;
using UnityEngine;

namespace Stilargo.Gameplay.Sound
{
    /// <summary>For look reviews only: a soldier who keeps making noise, so a photo tour has waves to shoot.</summary>
    public sealed class SoundShowcase : MonoBehaviour
    {
        private const float IntervalSeconds = 1.6f;

        private static readonly (SoundCue Cue, float RadiusMetres)[] Noises =
        {
            (SoundCue.FootstepIndoor, 5f), (SoundCue.DoorOpen, 8f), (SoundCue.DoorClose, 16f)
        };

        private SoundField _field;
        private ISoundPlayer _player;
        private ICombatTarget _soldier;
        private float _secondsToNext;
        private int _made;

        public void Construct(SoundField field, ISoundPlayer player, ICombatTarget soldier)
        {
            _field = field ?? throw new ArgumentNullException(nameof(field));
            _player = player ?? throw new ArgumentNullException(nameof(player));
            _soldier = soldier ?? throw new ArgumentNullException(nameof(soldier));
        }

        private void Update()
        {
            _secondsToNext -= Time.deltaTime;
            if (_field == null || _secondsToNext > 0f)
            {
                return;
            }

            _secondsToNext = IntervalSeconds;
            (SoundCue cue, float radius) = Noises[_made % Noises.Length];
            _player.PlayAt(cue, _soldier.Position);
            _field.Make(_soldier.Position, radius);
            _made++;
            Debug.Log($"[SoundShowcase] {Time.timeSinceLevelLoad:0.0} s: {cue} at {_soldier.Position}, soldier {(_soldier.IsAlive ? "alive" : "dead")}, health {_soldier.HealthFraction:0.00}");
        }
    }
}
