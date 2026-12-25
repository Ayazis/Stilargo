using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Mutants;
using Stilargo.Gameplay.Rendering;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>
    /// Shows on the floor what each mutant near the player's soldiers can see: stronger where it would notice the nearest
    /// soldier the way that one moves now, fainter where only someone standing up would be noticed. Added at runtime and set
    /// up through <see cref="Construct"/>.
    /// </summary>
    public sealed class SightConeView : MonoBehaviour, IMarkerDisplay
    {
        // The shader sits in a Resources folder because nothing in the scene references it.
        private const string ShaderPath = "SightCone";
        // Volumes with a higher priority draw first; the fog of war has 0 and must cover rooms nobody has seen yet.
        private const float PriorityBeforeFog = 1f;
        private const float FullExposure = 1f;

        private readonly List<SightConeMesh> _cones = new List<SightConeMesh>();
        private readonly List<SightConeMesh> _shown = new List<SightConeMesh>();

        private IReadOnlyList<MutantAlertSource> _mutants;
        private IReadOnlyList<ICombatTarget> _soldiers;
        private SightConeSettings _settings;
        private SightConeColors _colors;
        private SightFan _fan;
        private CustomPassVolume _volume;
        private Func<Vector3, bool> _isBelowView = point => false;

        /// <param name="mutants">A live list of the mutants on the map.</param>
        /// <param name="soldiers">A live list of the player's soldiers.</param>
        public void Construct(IReadOnlyList<MutantAlertSource> mutants, IReadOnlyList<ICombatTarget> soldiers, SightConeSettings settings)
        {
            if (_mutants != null)
            {
                throw new InvalidOperationException($"{nameof(SightConeView)} is already constructed.");
            }

            _mutants = mutants ?? throw new ArgumentNullException(nameof(mutants));
            _soldiers = soldiers ?? throw new ArgumentNullException(nameof(soldiers));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _fan = new SightFan(settings.RaysPerCone);
            AddPassVolume();
        }

        public void UseColors(SightConeColors colors)
        {
            _colors = colors ?? throw new ArgumentNullException(nameof(colors));
        }

        /// <summary>Leaves out mutants on a storey below the one in view, which can still be seen through holes in the floor.</summary>
        public void LeaveOut(Func<Vector3, bool> isBelowView)
        {
            _isBelowView = isBelowView ?? throw new ArgumentNullException(nameof(isBelowView));
        }

        public void HideMarkers()
        {
            _volume.enabled = false;
        }

        public void ShowMarkers()
        {
            _volume.enabled = true;
        }

        private void AddPassVolume()
        {
            Shader shader = Resources.Load<Shader>(ShaderPath);
            if (shader == null)
            {
                throw new InvalidOperationException($"The sight cone shader is missing from Resources/{ShaderPath}.");
            }

            _volume = gameObject.AddComponent<CustomPassVolume>();
            _volume.isGlobal = true;
            _volume.injectionPoint = CustomPassInjectionPoint.AfterPostProcess;
            _volume.priority = PriorityBeforeFog;
            _volume.customPasses.Add(new SightConePass(shader, _settings, _shown));
        }

        // After the mutants have moved and turned this frame.
        private void LateUpdate()
        {
            _shown.Clear();
            if (_colors == null)
            {
                return;
            }

            for (int i = 0; i < _mutants.Count; i++)
            {
                MutantAlertSource mutant = _mutants[i];
                // One that is after somebody looks all around; its cone would only flood the rooms with red.
                bool isLooking = mutant.IsAwakeInSight && mutant.Alert != MutantAlert.Chasing;
                if (isLooking && !_isBelowView(mutant.Position) && TryFindNearestSoldier(mutant, out ICombatTarget soldier))
                {
                    Show(mutant, soldier);
                }
            }
        }

        private void OnDestroy()
        {
            _shown.Clear();
            foreach (SightConeMesh cone in _cones)
            {
                cone.Dispose();
            }
        }

        private void Show(MutantAlertSource mutant, ICombatTarget soldier)
        {
            SightConeMesh cone = NextCone();
            if (cone.NeedsRefresh(mutant, Time.time))
            {
                _fan.Trace(mutant.Senses, mutant.Position.ToNumerics());
                cone.Rebuild(mutant, _fan.Outline, Time.time + _settings.RefreshIntervalSeconds);
            }

            cone.Paint(_colors.Of(mutant.Alert), soldier is IStealthTarget stealth ? stealth.VisibilityMultiplier : FullExposure);
            _shown.Add(cone);
        }

        private SightConeMesh NextCone()
        {
            if (_shown.Count == _cones.Count)
            {
                _cones.Add(new SightConeMesh());
            }

            return _cones[_shown.Count];
        }

        private bool TryFindNearestSoldier(MutantAlertSource mutant, out ICombatTarget nearest)
        {
            nearest = null;
            System.Numerics.Vector3 position = mutant.Position.ToNumerics();
            float nearestMetres = _settings.ShowDistanceMetres;
            for (int i = 0; i < _soldiers.Count; i++)
            {
                ICombatTarget soldier = _soldiers[i];
                if (soldier == null || !soldier.IsAlive)
                {
                    continue;
                }

                float metres = GroundDistance.Between(position, soldier.Position);
                if (metres <= nearestMetres)
                {
                    nearest = soldier;
                    nearestMetres = metres;
                }
            }

            return nearest != null;
        }
    }
}
