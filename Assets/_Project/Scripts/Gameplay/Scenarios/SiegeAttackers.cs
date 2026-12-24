using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Interiors;
using Stilargo.Gameplay.Mutants;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Scenarios
{
    /// <summary>The mutants sent at the safe house: each wave comes from another side, and they head for its middle.</summary>
    public sealed class SiegeAttackers
    {
        // Turning by the golden angle keeps later waves from coming down an earlier one's path.
        private const float DegreesBetweenWaves = 137.5f;

        private readonly MutantDirector _mutants;
        private readonly StartHouse _house;
        private readonly float _distanceMetres;
        private readonly List<CombatUnit> _sent = new List<CombatUnit>();
        private int _waves;

        public SiegeAttackers(MutantDirector mutants, StartHouse house, float distanceMetres)
        {
            _mutants = mutants != null ? mutants : throw new ArgumentNullException(nameof(mutants));
            _house = house ?? throw new ArgumentNullException(nameof(house));
            _distanceMetres = distanceMetres;
        }

        public int StandingCount => _sent.Count(mutant => mutant != null && mutant.IsAlive);

        public void Send(int count)
        {
            Vector3 middle = _house.Frame.Centre;
            Vector3 from = Quaternion.AngleAxis(DegreesBetweenWaves * _waves, Vector3.up) * Vector3.forward * _distanceMetres;
            _waves++;
            _sent.AddRange(_mutants.SendAgainst(middle.ToNumerics(), middle + from, count));
        }

        public void GiveUp()
        {
            foreach (CombatUnit mutant in _sent.Where(mutant => mutant != null && mutant.IsAlive))
            {
                mutant.GetComponent<MutantWanderer>().StopBesieging();
            }
        }
    }
}
