using System;
using Stilargo.Core.Fog;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Composition;
using Stilargo.Gameplay.Fog;
using Stilargo.Gameplay.Rendering;
using Stilargo.Gameplay.Scavenging;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.World
{
    /// <summary>
    /// Connects units to the world: the player's units see through the fog and scavenge loot,
    /// enemies hide in the fog, and the money label follows the wallet.
    /// List it after <see cref="WorldInstaller"/>, whose services exist only once it has installed.
    /// </summary>
    public sealed class UnitWorldInstaller : Installer
    {
        [SerializeField] private WorldInstaller _world;
        [SerializeField] private VisionSourceComponent[] _visionSources;
        [SerializeField] private ScavengerComponent[] _scavengers;
        [SerializeField] private FogHideable[] _fogHideables;

        private VisionSettings _vision;
        private SeeThroughCrowns _crowns;

        public override void Install(GameContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            ValidateReferences();
            _vision = context.Config.Vision;
            _crowns = new GameObject("See-through Crowns").AddComponent<SeeThroughCrowns>();
            _crowns.Construct(context.Config.Woodland.SeeThroughRadiusMetres);
            foreach (VisionSourceComponent visionSource in _visionSources)
            {
                visionSource.Construct(_world.VisibilityGrid, _vision);
                FollowOwn(visionSource);
            }

            foreach (ScavengerComponent scavenger in _scavengers)
            {
                scavenger.Construct(_world.ScavengingArea);
            }

            foreach (FogHideable hideable in _fogHideables)
            {
                SetUpHideable(hideable);
            }

            context.Recruits.PlayerUnitJoined += SetUpPlayerRecruit;
            context.Recruits.EnemyUnitJoined += SetUpEnemyRecruit;
        }

        // A recruit is a copy of a scene unit, so it carries the same components; they only need constructing.
        private void SetUpPlayerRecruit(SelectableUnit unit)
        {
            RequireComponent<VisionSourceComponent>(unit).Construct(_world.VisibilityGrid, _vision);
            FollowOwn(unit);
            RequireComponent<ScavengerComponent>(unit).Construct(_world.ScavengingArea);
        }

        private void SetUpEnemyRecruit(CombatUnit enemy)
        {
            SetUpHideable(RequireComponent<FogHideable>(enemy));
        }

        private void SetUpHideable(FogHideable hideable)
        {
            hideable.Construct(_world.UnitFog);
            _crowns.Follow(hideable.transform, () => hideable.IsShown);
        }

        // The player always sees their own soldiers.
        private void FollowOwn(Component unit)
        {
            _crowns.Follow(unit.transform, () => true);
        }

        private static T RequireComponent<T>(Component unit) where T : Component
        {
            T component = unit.GetComponent<T>();
            if (component == null)
            {
                throw new InvalidOperationException($"Recruit {unit.name} has no {typeof(T).Name}.");
            }

            return component;
        }

        private void ValidateReferences()
        {
            if (_world == null)
            {
                throw new InvalidOperationException($"{nameof(UnitWorldInstaller)} on '{name}' needs a world installer.");
            }

            if (_world.VisibilityGrid == null)
            {
                throw new InvalidOperationException($"{nameof(WorldInstaller)} has not installed yet; list it before {nameof(UnitWorldInstaller)}.");
            }

            RequireNoEmptySlots(_visionSources, "vision source");
            RequireNoEmptySlots(_scavengers, "scavenger");
            RequireNoEmptySlots(_fogHideables, "fog hideable");
        }

        private void RequireNoEmptySlots(UnityEngine.Object[] slots, string slotName)
        {
            if (slots == null)
            {
                throw new InvalidOperationException($"{nameof(UnitWorldInstaller)} on '{name}' has no {slotName} list.");
            }

            for (int index = 0; index < slots.Length; index++)
            {
                if (slots[index] == null)
                {
                    throw new InvalidOperationException($"{nameof(UnitWorldInstaller)} on '{name}' has an empty {slotName} slot at index {index}.");
                }
            }
        }
    }
}
