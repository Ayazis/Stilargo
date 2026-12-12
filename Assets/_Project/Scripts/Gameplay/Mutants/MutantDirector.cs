using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Stances;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Injuries;
using Stilargo.Core.Mutants;
using Stilargo.Gameplay.Animation;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>
    /// Spawns mutant groups on the streets as <see cref="MutantPopulation"/> asks, builds each mutant from a
    /// mutant body (already dressed by the body source) and counts the groups still alive.
    /// </summary>
    public sealed class MutantDirector : MonoBehaviour
    {
        // Group members stand in a small ring around the spawn point instead of on top of each other.
        private const float GroupSpacingMetres = 1.5f;
        private const float FullTurnRadians = 2f * Mathf.PI;

        private MutantSpawnSetup _setup;
        private MutantWorld _world;
        private MutantPopulation _population;
        private IRandomSource _random;
        private int _aliveGroupCount;

        public int AliveGroupCount => _aliveGroupCount;

        private bool IsConstructed => _setup != null;

        private MutantSettings Settings => _setup.Settings;

        public void Construct(MutantSpawnSetup setup, MutantWorld world)
        {
            if (IsConstructed)
            {
                throw new InvalidOperationException($"{nameof(MutantDirector)} is already constructed.");
            }

            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (!world.HasSight)
            {
                throw new ArgumentException($"{nameof(MutantWorld)} needs {nameof(MutantWorld.WithSight)} before mutants can spawn.", nameof(world));
            }

            _setup = setup ?? throw new ArgumentNullException(nameof(setup));
            _world = world;
            _population = new MutantPopulation(setup.Settings);
            _random = new SystemRandomSource();
        }

        private void Update()
        {
            if (!IsConstructed)
            {
                return;
            }

            int groupsToSpawn = _population.Tick(Time.deltaTime, _aliveGroupCount);
            for (int group = 0; group < groupsToSpawn; group++)
            {
                TrySpawnGroup();
            }
        }

        private void TrySpawnGroup()
        {
            // No safe street spot this time; the population asks again after the next spawn interval.
            if (!_world.Area.TryFindSpawnPoint(out Vector3 home))
            {
                Debug.Log("[Mutants] No street spot far enough from soldiers; trying again later.");
                return;
            }

            var group = new MutantGroup();
            group.Wiped += OnGroupWiped;
            int size = UnityEngine.Random.Range(Settings.MinGroupSize, Settings.MaxGroupSize + 1);
            for (int member = 0; member < size; member++)
            {
                group.Add(SpawnMutant(home, RingOffset(member, size)));
            }

            _aliveGroupCount++;
            Debug.Log($"[Mutants] A group of {size} appeared at ({home.x:0}, {home.z:0}); {_aliveGroupCount} groups roam.");
        }

        private static Vector3 RingOffset(int member, int size)
        {
            float angle = FullTurnRadians * member / size;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * GroupSpacingMetres;
        }

        private CombatUnit SpawnMutant(Vector3 home, Vector3 offset)
        {
            CombatUnit body = _world.Bodies.Create(home + offset);
            HideHitEffect(body);
            body.GetComponent<NavMeshAgent>().speed = Settings.MoveSpeedMetresPerSecond;

            AutonomousUnit legs = body.GetComponent<AutonomousUnit>();
            legs.Construct();
            var senses = new MutantSenses(Settings, _world.SightLine, _world.Shelters);
            UnitCombat combat = CreateCombat();
            combat.UseTargetFilter(senses);
            var vitals = new SoldierVitals(Settings.MaxHealth, _setup.Injuries, _random);
            body.Construct(new CombatUnitSetup(combat, vitals, _setup.Humans).WithOrders(legs.Orders));
            Animate(body, combat);
            AddWanderer(body, home, senses);
            _world.Registry.Register(body);
            return body;
        }

        // The fallback look (a tinted soldier) keeps the soldier's animation view.
        private void Animate(CombatUnit body, UnitCombat combat)
        {
            MutantAnimationView view = body.GetComponentInChildren<MutantAnimationView>();
            if (view == null)
            {
                body.GetComponent<UnitAnimationView>().Construct(combat);
                return;
            }

            view.Construct(body, Settings);
        }

        private UnitCombat CreateCombat()
        {
            var weapon = new Weapon(Settings.ToWeaponSettings(), _random);
            var awareness = new CombatAwareness(Settings.SightRangeMetres, new AlwaysVisible());
            var combat = new UnitCombat(weapon, new NearestTargetPriority(), awareness);
            combat.SetStance(new AggressiveStance());
            return combat;
        }

        private void AddWanderer(CombatUnit body, Vector3 home, MutantSenses senses)
        {
            var wander = new MutantWander(Settings, _random, home.ToNumerics());
            var mind = new MutantMind(senses, new PreySense(_setup.Humans), _setup.Humans);
            MutantWanderer wanderer = body.gameObject.AddComponent<MutantWanderer>();
            wanderer.Construct(body, wander, mind);
            wanderer.UsePaces(Settings);
        }

        // Mutants bite instead of shoot, so the soldier's muzzle flash and tracer effect must not play.
        private static void HideHitEffect(CombatUnit body)
        {
            HitEffectView hitEffect = body.GetComponentInChildren<HitEffectView>(true);
            if (hitEffect == null || hitEffect.gameObject == body.gameObject)
            {
                return;
            }

            hitEffect.gameObject.SetActive(false);
        }

        private void OnGroupWiped()
        {
            _aliveGroupCount--;
        }
    }
}
