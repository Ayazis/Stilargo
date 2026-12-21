using System;
using Stilargo.Core.Audio;
using Stilargo.Core.Combat;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Mutants;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Stilargo.Gameplay.Audio
{
    /// <summary>The sounds of one mutant: shuffling, groaning, a soft grunt on spotting prey, now and then a shout when attacking, pain and death.</summary>
    public sealed class MutantSoundEmitter : MonoBehaviour
    {
        private CombatUnit _unit;
        private MutantWanderer _wanderer;
        private ISoundPlayer _sounds;
        private SoundscapeSettings _soundscape;
        private StrideCounter _stride;
        private Vector3 _lastPosition;
        private float _lastHealth;
        private float _growlAt;
        private float _hurtReadyAt;
        private bool _wasChasing;
        private bool _isSubscribed;

        private bool IsConstructed => _unit != null;

        public void Construct(CombatUnit unit, ISoundPlayer sounds, SoundscapeSettings soundscape)
        {
            if (IsConstructed)
            {
                throw new InvalidOperationException($"{name} already has its sounds.");
            }

            _unit = unit != null ? unit : throw new ArgumentNullException(nameof(unit));
            _sounds = sounds ?? throw new ArgumentNullException(nameof(sounds));
            _soundscape = soundscape ?? throw new ArgumentNullException(nameof(soundscape));
            _wanderer = unit.GetComponent<MutantWanderer>();
            _stride = new StrideCounter(soundscape.MutantStrideMetres);
            _lastPosition = transform.position;
            _lastHealth = unit.HealthFraction;
            ScheduleGrowl();
            Subscribe();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            if (!IsConstructed)
            {
                return;
            }

            Vector3 position = transform.position;
            float walked = Vector3.Distance(position, _lastPosition);
            _lastPosition = position;
            if (!_unit.IsAlive)
            {
                return;
            }

            if (_stride.Walk(walked))
            {
                _sounds.PlayAt(SoundCue.MutantFootstep, _unit.Position);
            }

            ListenForAlarm();
            ListenForPain();
            GrowlNowAndThen();
        }

        private void ListenForAlarm()
        {
            bool isChasing = _wanderer != null && _wanderer.Mind.IsChasing;
            if (isChasing && !_wasChasing)
            {
                _sounds.PlayAt(SoundCue.MutantGrowl, _unit.Position);
                ScheduleGrowl();
            }

            _wasChasing = isChasing;
        }

        private void ListenForPain()
        {
            float health = _unit.HealthFraction;
            bool wasHurt = health < _lastHealth;
            _lastHealth = health;
            if (wasHurt && Time.time >= _hurtReadyAt)
            {
                _hurtReadyAt = Time.time + _soundscape.HurtCooldownSeconds;
                _sounds.PlayAt(SoundCue.MutantHurt, _unit.Position);
            }
        }

        private void GrowlNowAndThen()
        {
            if (Time.time < _growlAt)
            {
                return;
            }

            _sounds.PlayAt(SoundCue.MutantGrowl, _unit.Position);
            ScheduleGrowl();
        }

        private void ScheduleGrowl()
        {
            _growlAt = Time.time + _soundscape.GrowlInterval.At(Random.value);
        }

        private void Subscribe()
        {
            if (!IsConstructed || _isSubscribed)
            {
                return;
            }

            _unit.Combat.Fired += OnAttack;
            _unit.Combat.Missed += OnAttack;
            _unit.Downed += OnDowned;
            _isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_isSubscribed)
            {
                return;
            }

            _unit.Combat.Fired -= OnAttack;
            _unit.Combat.Missed -= OnAttack;
            _unit.Downed -= OnDowned;
            _isSubscribed = false;
        }

        private void OnAttack(ICombatTarget target)
        {
            if (Random.value >= _soundscape.AttackShoutChance)
            {
                return;
            }

            _sounds.PlayAt(SoundCue.MutantAttack, _unit.Position);
        }

        private void OnDowned()
        {
            _sounds.PlayAt(SoundCue.MutantDeath, _unit.Position);
        }
    }
}
