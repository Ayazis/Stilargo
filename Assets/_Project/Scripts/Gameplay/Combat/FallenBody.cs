using System;
using UnityEngine;

namespace Stilargo.Gameplay.Combat
{
    /// <summary>
    /// What is left of a soldier that bled out: the body, already lying down, stays in the street for a while and
    /// then sinks out of sight. Death reads as an event in the fight instead of a unit blinking out.
    /// </summary>
    public sealed class FallenBody : MonoBehaviour
    {
        private const float SinkSeconds = 1.5f;
        private const float SinkDepthMetres = 0.6f;

        private float _lieSeconds;
        private float _age;
        private Vector3 _restingPosition;

        /// <summary>Detaches <paramref name="body"/> from its dying unit; it removes itself afterwards.</summary>
        public static void Lay(Transform body, float lieSeconds)
        {
            if (body == null)
            {
                throw new ArgumentNullException(nameof(body));
            }

            if (!(lieSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(lieSeconds), lieSeconds, "Must be a non-negative number.");
            }

            body.SetParent(null, true);
            Animator animator = body.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.enabled = false;
            }

            body.gameObject.AddComponent<FallenBody>().Begin(lieSeconds);
        }

        private void Begin(float lieSeconds)
        {
            _lieSeconds = lieSeconds;
            _restingPosition = transform.position;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float sink = Mathf.Clamp01((_age - _lieSeconds) / SinkSeconds);
            transform.position = _restingPosition + (Vector3.down * (SinkDepthMetres * sink));
            if (sink >= 1f)
            {
                Destroy(gameObject);
            }
        }
    }
}
