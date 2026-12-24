using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Mutants;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Interiors;
using Stilargo.Gameplay.Mutants;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Flashlights
{
    /// <summary>
    /// Lets mutants notice flashlights: a soldier whose light is on stands out more, and a mutant the light falls on goes
    /// to look, also when it comes from under a door. Like the light itself it only works inside the walkable houses.
    /// </summary>
    public sealed class FlashlightGlare : MonoBehaviour
    {
        private const float Unlit = 1f;

        private readonly Dictionary<CombatUnit, LightNotice> _notices = new Dictionary<CombatUnit, LightNotice>();
        private readonly List<LightBeam> _beams = new List<LightBeam>();
        private LightSettings _settings;
        private ISightLine _sight;
        private WalkableHouses _houses;
        private Peeking _peeking;
        private IReadOnlyList<ICombatTarget> _soldiers;
        private IReadOnlyList<ICombatTarget> _mutants;
        private float _coneDegrees;

        public void Construct(LightSettings settings, ISightLine sight, WalkableHouses houses, Peeking peeking)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _sight = sight ?? throw new ArgumentNullException(nameof(sight));
            _houses = houses ?? throw new ArgumentNullException(nameof(houses));
            _peeking = peeking ?? throw new ArgumentNullException(nameof(peeking));
        }

        /// <param name="coneDegrees">How wide a held flashlight shines.</param>
        public void Between(IReadOnlyList<ICombatTarget> soldiers, IReadOnlyList<ICombatTarget> mutants, float coneDegrees)
        {
            _soldiers = soldiers ?? throw new ArgumentNullException(nameof(soldiers));
            _mutants = mutants ?? throw new ArgumentNullException(nameof(mutants));
            _coneDegrees = coneDegrees;
        }

        private void Update()
        {
            if (_soldiers == null)
            {
                return;
            }

            _beams.Clear();
            for (int index = 0; index < _soldiers.Count; index++)
            {
                if (_soldiers[index] is CombatUnit soldier && soldier != null && soldier.IsAlive)
                {
                    AddBeamOf(soldier);
                }
            }

            for (int index = 0; index < _mutants.Count; index++)
            {
                if (_mutants[index] is CombatUnit mutant && mutant != null && mutant.IsAlive)
                {
                    NoticeOf(mutant).Tick(SourceOfLightOn(mutant.Position), Time.deltaTime);
                }
            }
        }

        private void AddBeamOf(CombatUnit soldier)
        {
            PeekView peek = _peeking.Peeker is Component peeker && peeker.gameObject == soldier.gameObject ? _peeking.View : null;
            bool isLit = soldier.Combat.Gear != null && soldier.Combat.Gear.IsLightOn && _houses.At(soldier.transform.position) != null;
            soldier.SetLightVisibility(isLit ? _settings.VisibilityMultiplier : Unlit);
            if (!isLit)
            {
                return;
            }

            _beams.Add(peek == null
                ? new LightBeam(soldier.Position, soldier.transform.forward.ToNumerics(), _coneDegrees, _settings.NoticeRangeMetres)
                : new LightBeam(
                    new System.Numerics.Vector3(peek.Position.X, soldier.Position.Y, peek.Position.Z),
                    new System.Numerics.Vector3(peek.Facing.X, 0f, peek.Facing.Y),
                    peek.ViewAngleDegrees,
                    _settings.NoticeRangeMetres));
        }

        private System.Numerics.Vector3? SourceOfLightOn(System.Numerics.Vector3 mutant)
        {
            foreach (LightBeam beam in _beams)
            {
                if (beam.Reaches(mutant) && _sight.IsClear(beam.Source, mutant))
                {
                    return beam.Source;
                }
            }

            return null;
        }

        private LightNotice NoticeOf(CombatUnit mutant)
        {
            if (!_notices.TryGetValue(mutant, out LightNotice notice))
            {
                notice = new LightNotice(mutant.GetComponent<MutantWanderer>().Mind, _settings);
                _notices.Add(mutant, notice);
                mutant.Died += () => _notices.Remove(mutant);
            }

            return notice;
        }
    }
}
