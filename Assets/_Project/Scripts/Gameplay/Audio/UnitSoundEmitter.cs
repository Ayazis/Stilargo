using System;
using Stilargo.Core.Audio;
using Stilargo.Core.Combat;
using Stilargo.Gameplay.Combat;
using UnityEngine;

namespace Stilargo.Gameplay.Audio
{
    /// <summary>The sounds of one soldier: footsteps, shots, strikes, reloading, pain and death.</summary>
    public sealed class UnitSoundEmitter : MonoBehaviour
    {
        private CombatUnit _unit;
        private UnitSoundSetup _setup;
        private StrideCounter _stride;
        private Vector3 _lastPosition;
        private float _lastHealth;
        private float _hurtReadyAt;
        private bool _isSubscribed;

        private bool IsConstructed => _unit != null;

        private bool HoldsPistol => _unit.Combat.Gear != null && _unit.Combat.Gear.Equipped == Equipment.Pistol;

        public void Construct(CombatUnit unit, UnitSoundSetup setup)
        {
            if (IsConstructed)
            {
                throw new InvalidOperationException($"{name} already has its sounds.");
            }

            _unit = unit != null ? unit : throw new ArgumentNullException(nameof(unit));
            _setup = setup ?? throw new ArgumentNullException(nameof(setup));
            _stride = new StrideCounter(setup.Soundscape.StrideMetres);
            _lastPosition = transform.position;
            _lastHealth = unit.HealthFraction;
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

            ListenForSteps();
            ListenForPain();
        }

        private void ListenForSteps()
        {
            Vector3 position = transform.position;
            float walked = Vector3.Distance(position, _lastPosition);
            _lastPosition = position;
            if (_unit.IsOnFoot && _stride.Walk(walked))
            {
                _setup.Sounds.PlayAt(StepCue(), _unit.Position);
            }
        }

        private SoundCue StepCue()
        {
            if (_unit.Combat.Movement.IsSneaking)
            {
                return SoundCue.FootstepSneak;
            }

            return _setup.IsIndoors(transform.position) ? SoundCue.FootstepIndoor : SoundCue.FootstepOutdoor;
        }

        private void ListenForPain()
        {
            float health = _unit.HealthFraction;
            bool wasHurt = health < _lastHealth;
            _lastHealth = health;
            if (wasHurt && !_unit.IsDown && Time.time >= _hurtReadyAt)
            {
                Cry();
            }
        }

        private void Cry()
        {
            _hurtReadyAt = Time.time + _setup.Soundscape.HurtCooldownSeconds;
            _setup.Sounds.PlayAt(SoundCue.SoldierHurt, _unit.Position);
        }

        private void Subscribe()
        {
            if (!IsConstructed || _isSubscribed)
            {
                return;
            }

            _unit.Combat.Fired += OnShotHit;
            _unit.Combat.Missed += OnShotMissed;
            _unit.Combat.Struck += OnStruck;
            _unit.Downed += Cry;
            _unit.Died += OnDied;
            if (_unit.Combat.Gear != null)
            {
                _unit.Combat.Gear.ReloadStarted += OnReloadStarted;
                _unit.Combat.Gear.Bandaged += OnBandaged;
            }

            _isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_isSubscribed)
            {
                return;
            }

            _unit.Combat.Fired -= OnShotHit;
            _unit.Combat.Missed -= OnShotMissed;
            _unit.Combat.Struck -= OnStruck;
            _unit.Downed -= Cry;
            _unit.Died -= OnDied;
            if (_unit.Combat.Gear != null)
            {
                _unit.Combat.Gear.ReloadStarted -= OnReloadStarted;
                _unit.Combat.Gear.Bandaged -= OnBandaged;
            }

            _isSubscribed = false;
        }

        private void OnShotHit(ICombatTarget target)
        {
            PlayShot();
            _setup.Sounds.PlayAt(SoundCue.BulletHit, target.Position);
        }

        private void OnShotMissed(ICombatTarget target)
        {
            PlayShot();
            _setup.Sounds.PlayAt(SoundCue.BulletMiss, target.Position);
        }

        private void PlayShot()
        {
            _setup.Sounds.PlayAt(HoldsPistol ? SoundCue.PistolShot : _setup.RifleShot, _unit.Position);
        }

        private void OnStruck(System.Numerics.Vector3 point)
        {
            bool hasKnife = _unit.Combat.Gear != null && _unit.Combat.Gear.HasKnife;
            _setup.Sounds.PlayAt(hasKnife ? SoundCue.KnifeStrike : SoundCue.PunchStrike, point);
        }

        private void OnReloadStarted()
        {
            _setup.Sounds.PlayAt(HoldsPistol ? SoundCue.PistolReload : SoundCue.RifleReload, _unit.Position);
        }

        private void OnBandaged()
        {
            _setup.Sounds.PlayAt(SoundCue.Bandage, _unit.Position);
        }

        private void OnDied()
        {
            _setup.Sounds.PlayAt(SoundCue.Death, _unit.Position);
        }
    }
}
