using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Water;
using Stilargo.Gameplay.Rendering;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Combat
{
    /// <summary>
    /// Draws a brief tracer from the muzzle to whatever the unit shot. The muzzle is the rifle's barrel tip once
    /// <see cref="UseMuzzle"/> is called, otherwise this transform.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class HitEffectView : MonoBehaviour
    {
        // After the rifle has been placed for this frame, so the tracer stays on its barrel.
        private const int ExecutionOrder = 200;
        private const int TracerPointCount = 2;
        private const float DefaultTracerSeconds = 0.1f;
        private const float ChestMetres = 1f;
        private const float StrayShotMetres = 80f;

        [SerializeField] private LineRenderer _lineRenderer;
        [SerializeField, Min(0f)] private float _tracerSeconds = DefaultTracerSeconds;

        private UnitCombat _combat;
        private Transform _muzzle;
        private ImpactDust _impactDust;
        private IOpenWater _water;
        private float _hideAtTime;
        private bool _isSubscribed;

        private bool IsConstructed => _combat != null;

        private void Awake()
        {
            HideTracer();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
            HideTracer();
        }

        public void Construct(UnitCombat combat)
        {
            if (IsConstructed)
            {
                throw new InvalidOperationException($"{name} is already constructed.");
            }

            if (_lineRenderer == null)
            {
                throw new InvalidOperationException($"{name} needs a LineRenderer assigned.");
            }

            _combat = combat ?? throw new ArgumentNullException(nameof(combat));
            Subscribe();
        }

        /// <summary>Starts tracers at <paramref name="muzzle"/> instead of this transform.</summary>
        public void UseMuzzle(Transform muzzle)
        {
            if (muzzle == null)
            {
                throw new ArgumentNullException(nameof(muzzle));
            }

            _muzzle = muzzle;
        }

        /// <summary>Throws up dust where each shot lands.</summary>
        public void UseImpactDust(ImpactDust impactDust)
        {
            if (impactDust == null)
            {
                throw new ArgumentNullException(nameof(impactDust));
            }

            _impactDust = impactDust;
        }

        /// <summary>Lets shots that go wide splash into the water behind their target.</summary>
        public void UseWater(IOpenWater water)
        {
            _water = water ?? throw new ArgumentNullException(nameof(water));
        }

        private void LateUpdate()
        {
            if (_lineRenderer == null || !_lineRenderer.enabled)
            {
                return;
            }

            if (Time.time >= _hideAtTime)
            {
                HideTracer();
                return;
            }

            _lineRenderer.SetPosition(0, TracerStart());
        }

        private void OnFired(ICombatTarget target)
        {
            DrawTracer(target);
            ThrowDust(target);
        }

        // Past the target at chest height the bullet flies on, and comes down in the water if there is any.
        private void OnMissed(ICombatTarget target)
        {
            DrawTracer(target);
            Vector3 muzzle = TracerStart();
            Vector3 way = target.Position.ToUnity() + (Vector3.up * ChestMetres) - muzzle;
            if (_water == null || !_water.TryHit(muzzle.ToNumerics(), way.ToNumerics(), out System.Numerics.Vector3 splash)
                || Physics.Linecast(target.Position.ToUnity() + (Vector3.up * ChestMetres), splash.ToUnity())
                || Vector3.Distance(muzzle, splash.ToUnity()) > StrayShotMetres)
            {
                ThrowDust(target);
                return;
            }

            _water.Splash(splash, SplashKind.Bullet);
        }

        private void DrawTracer(ICombatTarget target)
        {
            _lineRenderer.positionCount = TracerPointCount;
            _lineRenderer.SetPosition(0, TracerStart());
            _lineRenderer.SetPosition(1, target.Position.ToUnity());
            _lineRenderer.enabled = true;
            _hideAtTime = Time.time + _tracerSeconds;
        }

        private void ThrowDust(ICombatTarget target)
        {
            if (_impactDust != null)
            {
                Vector3 landed = target.Position.ToUnity();
                _impactDust.Burst(new Vector3(landed.x, 0f, landed.z));
            }
        }

        // The rifle stays behind with a fallen body, so fall back to this transform once it is gone.
        private Vector3 TracerStart()
        {
            return _muzzle == null ? transform.position : _muzzle.position;
        }

        private void HideTracer()
        {
            if (_lineRenderer != null)
            {
                _lineRenderer.enabled = false;
            }
        }

        private void Subscribe()
        {
            if (!IsConstructed || _isSubscribed)
            {
                return;
            }

            _combat.Fired += OnFired;
            _combat.Missed += OnMissed;
            _isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_isSubscribed)
            {
                return;
            }

            _combat.Fired -= OnFired;
            _combat.Missed -= OnMissed;
            _isSubscribed = false;
        }
    }
}
