using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Stances;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Injuries;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Mutants;
using Stilargo.Gameplay.Animation;
using Stilargo.Gameplay.City;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Interiors;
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
        private readonly List<MutantWanderer> _listeners = new List<MutantWanderer>();

        public int AliveGroupCount => _aliveGroupCount;

        /// <summary>Raised for every mutant once its body is ready.</summary>
        public event Action<CombatUnit> Spawned;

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

        public void MakeNoise(System.Numerics.Vector3 point, float radiusMetres)
        {
            foreach (MutantWanderer listener in _listeners)
            {
                if (listener != null)
                {
                    listener.Hear(point, radiusMetres);
                }
            }
        }

        public void HearGunshot(System.Numerics.Vector3 point)
        {
            foreach (MutantWanderer listener in _listeners)
            {
                if (listener != null)
                {
                    listener.HearLoud(point, Settings.GunshotRadiusMetres);
                }
            }
        }

        /// <summary>
        /// One-time sentry in a random ground-floor room away from the start room, plus one on every upper floor; returns
        /// the ground-floor room's floor and index, or null when nobody guards. Clearing the house never causes another
        /// group to spawn in it.
        /// </summary>
        public (int floor, int room)? GuardHouse(StartHouse house)
        {
            if (Settings.HousePatrolMetres <= 0f || Settings.StartGroupCount == 0)
            {
                return null;
            }

            var posts = new HousePatrols(house, Settings.HousePatrolMetres, _random);
            (int floor, int room)? guarded = null;
            foreach (FloorLayout floor in house.Layout.Floors)
            {
                if (posts.TryChooseRoute(floor, out var route))
                {
                    var guard = new MutantWander(Settings, _random, route.home.ToNumerics()).PatrolTo(route.post.ToNumerics());
                    CombatUnit sentry = SpawnMutant(route.home, guard);
                    sentry.transform.rotation = posts.FacingAwayFromArrival(route.home);
                    guarded = guarded ?? (route.floor, route.room);
                }
            }

            return guarded;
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
                var wander = new MutantWander(Settings, _random, home.ToNumerics());
                group.Add(SpawnMutant(home + RingOffset(member, size), wander));
            }

            _aliveGroupCount++;
            Debug.Log($"[Mutants] A group of {size} appeared at ({home.x:0}, {home.z:0}); {_aliveGroupCount} groups roam.");
        }

        private static Vector3 RingOffset(int member, int size)
        {
            float angle = FullTurnRadians * member / size;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * GroupSpacingMetres;
        }

        private CombatUnit SpawnMutant(Vector3 position, MutantWander wander)
        {
            CombatUnit body = _world.Bodies.Create(position);
            HideHitEffect(body);
            NavMeshAgent agent = body.GetComponent<NavMeshAgent>();
            agent.speed = Settings.MoveSpeedMetresPerSecond;
            agent.areaMask &= ~CanalFerry.AreaMask;

            AutonomousUnit legs = body.GetComponent<AutonomousUnit>();
            legs.Construct();
            var senses = new MutantSenses(Settings, _world.SightLine, _world.Shelters);
            var mind = new MutantMind(senses, Settings, _setup.Humans);
            UnitCombat combat = CreateCombat();
            combat.UseTargetFilter(mind);
            var vitals = new SoldierVitals(Settings.MaxHealth, _setup.Injuries, _random);
            body.Construct(new CombatUnitSetup(combat, vitals, _setup.Humans).WithOrders(legs.Orders));
            body.EnableHitReactions(Settings.HitReactionCooldownSeconds);
            // The view reads the wanderer, so it must be there first.
            AddWanderer(body, wander, mind);
            Animate(body, combat);
            _world.Registry.Register(body);
            Spawned?.Invoke(body);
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
            combat.UseMutantAttacks();
            combat.SetStance(new AggressiveStance());
            return combat;
        }

        private void AddWanderer(CombatUnit body, MutantWander wander, MutantMind mind)
        {
            MutantWanderer wanderer = body.gameObject.AddComponent<MutantWanderer>();
            wanderer.Construct(body, wander, mind);
            wanderer.UsePaces(Settings);
            _listeners.RemoveAll(other => other == null);
            _listeners.Add(wanderer);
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
