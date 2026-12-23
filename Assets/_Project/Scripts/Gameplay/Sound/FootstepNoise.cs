using System;
using Stilargo.Core.Audio;
using Stilargo.Core.Combat;
using Stilargo.Core.Sound;
using Stilargo.Gameplay.Animation;
using Stilargo.Gameplay.Combat;
using UnityEngine;

namespace Stilargo.Gameplay.Sound
{
    /// <summary>
    /// Makes a sound for every step a soldier takes, as its foot lands. Crawling has no footfalls, so there every
    /// stretch of ground counts as one.
    /// </summary>
    public sealed class FootstepNoise : MonoBehaviour
    {
        private CombatUnit _unit;
        private UnitAnimationView _animation;
        private SoundField _sounds;
        private StrideCounter _crawl;
        private Vector3 _lastPosition;
        private bool _isSubscribed;

        private bool IsConstructed => _unit != null;

        private bool IsCrawling => _unit.Combat.Movement.Current == Posture.Prone;

        private void Awake()
        {
            _animation = GetComponent<UnitAnimationView>();
        }

        public void Construct(CombatUnit unit, SoundField sounds, SoundTravelSettings settings)
        {
            if (IsConstructed)
            {
                throw new InvalidOperationException($"{name} already makes footstep noise.");
            }

            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            _unit = unit != null ? unit : throw new ArgumentNullException(nameof(unit));
            _sounds = sounds ?? throw new ArgumentNullException(nameof(sounds));
            _crawl = new StrideCounter(settings.ProneStrideMetres);
            _lastPosition = transform.position;
            Subscribe();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            if (_isSubscribed)
            {
                _animation.FootPlanted -= OnFootPlanted;
                _isSubscribed = false;
            }
        }

        private void Update()
        {
            if (!IsConstructed)
            {
                return;
            }

            Vector3 position = transform.position;
            float crawled = Vector3.Distance(position, _lastPosition);
            _lastPosition = position;
            if (_unit.IsOnFoot && IsCrawling && _crawl.Walk(crawled))
            {
                MakeStep();
            }
        }

        private void Subscribe()
        {
            if (IsConstructed && isActiveAndEnabled && !_isSubscribed)
            {
                _animation.FootPlanted += OnFootPlanted;
                _isSubscribed = true;
            }
        }

        private void OnFootPlanted()
        {
            if (_unit.IsOnFoot && !IsCrawling)
            {
                MakeStep();
            }
        }

        private void MakeStep()
        {
            _sounds.Make(_unit.Position, _unit.NoiseRadiusMetres);
        }
    }
}
