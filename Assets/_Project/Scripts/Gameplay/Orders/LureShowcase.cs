using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Selection;
using Stilargo.Core.Water;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Orders
{
    /// <summary>
    /// For photo tours of the water: a soldier on the quay nearest to where the camera looks throws pebbles and bottles in
    /// by turns. It aims and clicks through <see cref="StealthOrders"/> like the player does and logs what came of it.
    /// </summary>
    public sealed class LureShowcase : MonoBehaviour
    {
        private const float QuaySearchMetres = 16f;
        private const float FurthestFromViewMetres = 14f;
        private const float ThrowMetres = 6f;

        private StealthOrders _orders;
        private IOpenWater _water;
        private CombatUnit _soldier;
        private ISelectable _selected;
        private Transform _viewer;
        private bool _isBottleNext = true;

        public void Construct(StealthOrders orders, IOpenWater water, (CombatUnit Unit, ISelectable Selected) soldier)
        {
            _orders = orders ?? throw new ArgumentNullException(nameof(orders));
            _water = water ?? throw new ArgumentNullException(nameof(water));
            _soldier = soldier.Unit != null ? soldier.Unit : throw new ArgumentNullException(nameof(soldier));
            _selected = soldier.Selected ?? throw new ArgumentNullException(nameof(soldier));
            _orders.Thrown += (point, isBottle) => Log($"{(isBottle ? "bottle" : "pebble")} landed at {point}, in water: {_water.IsWaterAt(point)}, player reads: {_orders.Hint}");
            _orders.NoiseMade += (point, radius) => Log($"mutants hear it from {point} within {radius:0.#} m");
        }

        public void LookThrough(Camera viewer)
        {
            _viewer = viewer != null ? viewer.transform : throw new ArgumentNullException(nameof(viewer));
        }

        private void Update()
        {
            if (!_water.TryHit(_viewer.position.ToNumerics(), _viewer.forward.ToNumerics(), out System.Numerics.Vector3 middle))
            {
                return;
            }

            StandNear(middle.ToUnity());
            if (_orders.CanDistract)
            {
                Throw(middle.ToUnity());
            }
        }

        private void StandNear(Vector3 view)
        {
            if (Vector3.Distance(_soldier.transform.position, view) <= FurthestFromViewMetres)
            {
                return;
            }

            if (NavMesh.SamplePosition(view, out NavMeshHit quay, QuaySearchMetres, NavMesh.AllAreas))
            {
                _soldier.GetComponent<NavMeshAgent>().Warp(quay.position);
            }
        }

        private void Throw(Vector3 view)
        {
            if (_isBottleNext)
            {
                _soldier.Combat.Gear.TryPack(PackItem.Bottle);
                _orders.AimBottle();
            }
            else
            {
                _orders.AimDistraction();
            }

            Vector3 outwards = Vector3.ProjectOnPlane(view - _soldier.transform.position, Vector3.up).normalized;
            Vector3 target = _soldier.transform.position + (outwards * ThrowMetres);
            target.y = view.y;
            bool wasAiming = _orders.IsAiming;
            _orders.TryHandle(new Ray(_viewer.position, target - _viewer.position), new List<ISelectable> { _selected });
            Log($"throws a {(_isBottleNext ? "bottle" : "pebble")} from {_soldier.transform.position} at {target}, aiming: {wasAiming}, player reads: {_orders.Hint}");
            _isBottleNext = !_isBottleNext;
        }

        private static void Log(string what)
        {
            Debug.Log($"[LureShowcase] {what}");
        }
    }
}
