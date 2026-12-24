using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Fog;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Rendering;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Interiors;
using UnityEngine;

namespace Stilargo.Gameplay.Flashlights
{
    /// <summary>
    /// Lights every living soldier who is indoors on a storey in view. Outside, and by day, everything is off. Runs after
    /// the weapon is in the soldier's hands, so a flashlight under a barrel doesn't lag behind it.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class SoldierLights : MonoBehaviour
    {
        private const int ExecutionOrder = 110;

        private readonly Dictionary<CombatUnit, SoldierLight> _lights = new Dictionary<CombatUnit, SoldierLight>();
        private readonly List<CombatUnit> _gone = new List<CombatUnit>();
        private LightingOptions _lighting;
        private IReadOnlyList<ICombatTarget> _soldiers;
        private WalkableHouses _houses;
        private FlashlightModels _models;
        private Peeking _peeking;

        public void Construct(LightingOptions lighting, IReadOnlyList<ICombatTarget> soldiers, WalkableHouses houses, FlashlightModels models)
        {
            _lighting = lighting ?? throw new ArgumentNullException(nameof(lighting));
            _soldiers = soldiers ?? throw new ArgumentNullException(nameof(soldiers));
            _houses = houses ?? throw new ArgumentNullException(nameof(houses));
            _models = models ?? throw new ArgumentNullException(nameof(models));
        }

        /// <summary>A peeking soldier's beam starts past the door they peek at.</summary>
        public void WatchPeeking(Peeking peeking)
        {
            _peeking = peeking ?? throw new ArgumentNullException(nameof(peeking));
        }

        private void LateUpdate()
        {
            if (_soldiers == null)
            {
                return;
            }

            ForgetFallen();
            EveningLight evening = _lighting.Current.Evening;
            foreach (ICombatTarget target in _soldiers)
            {
                if (target is CombatUnit soldier && soldier != null && soldier.IsAlive)
                {
                    Light(soldier, evening);
                }
            }
        }

        private void Light(CombatUnit soldier, EveningLight evening)
        {
            PeekView peek = PeekOf(soldier);
            float floorHeight = 0f;
            bool isLit = evening != null && (_houses.TryFindViewedFloor(soldier.transform.position, out floorHeight) || IsPeekingIn(peek, out floorHeight));
            if (!_lights.TryGetValue(soldier, out SoldierLight light))
            {
                light = new SoldierLight(soldier, transform, _models);
                _lights.Add(soldier, light);
            }

            if (isLit)
            {
                light.Shine(evening.Flashlight, floorHeight, peek);
                return;
            }

            light.GoOut();
        }

        private PeekView PeekOf(CombatUnit soldier)
        {
            return _peeking != null && _peeking.Peeker is Component peeker && peeker.gameObject == soldier.gameObject ? _peeking.View : null;
        }

        // Someone on the street who peeks in lights the room they look into.
        private bool IsPeekingIn(PeekView peek, out float floorHeight)
        {
            floorHeight = 0f;
            if (peek == null)
            {
                return false;
            }

            WorldPoint eye = peek.Position;
            return _houses.TryFindViewedFloor(new Vector3(eye.X, eye.Y, eye.Z), out floorHeight);
        }

        private void ForgetFallen()
        {
            _gone.Clear();
            foreach (CombatUnit soldier in _lights.Keys)
            {
                if (soldier == null || !soldier.IsAlive)
                {
                    _gone.Add(soldier);
                }
            }

            foreach (CombatUnit soldier in _gone)
            {
                _lights[soldier].Dispose();
                _lights.Remove(soldier);
            }
        }
    }
}
