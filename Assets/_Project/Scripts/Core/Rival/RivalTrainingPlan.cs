using System;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Training;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Keeps one of the rival's houses training once it holds enough of them: its safest rear house (not the base,
    /// farthest from the enemies it knows of, else from where the player came in), drilling the skill the squad
    /// needs most. Moves the training when another house becomes the safest.
    /// </summary>
    public sealed class RivalTrainingPlan
    {
        private readonly TrainingGrounds _grounds;
        private ClaimedHouse _current;

        public RivalTrainingPlan(TrainingGrounds grounds)
        {
            _grounds = grounds ?? throw new ArgumentNullException(nameof(grounds));
        }

        /// <summary>The house the rival trains in now, or null.</summary>
        public ClaimedHouse Current => _current;

        public void Update(RivalWorld world)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            ClaimedHouse rear = FindRearHouse(world);
            if (rear != _current && _current != null)
            {
                _grounds.Stop(_current);
            }

            _current = rear;
            if (rear != null)
            {
                _grounds.Train(rear, RivalRecruitChoice.NeededSkill(world.Squad.Units, world.Settings.Economy.SpecialistSkillLevel));
            }
        }

        private static ClaimedHouse FindRearHouse(RivalWorld world)
        {
            RivalHouses houses = world.Surroundings.Houses;
            ClaimedHouse[] standing = houses.OwnHouses.Houses.Where(house => house.IsAlive && house.IsOwnedBy(houses.OwnHouses.Team)).ToArray();
            if (standing.Length < world.Settings.Territory.TrainingMinHouses)
            {
                return null;
            }

            ClaimedHouse baseHouse = houses.OwnBase;
            return standing
                .Where(house => house != baseHouse)
                .OrderByDescending(house => DistanceFromDanger(world, house.Position))
                .FirstOrDefault();
        }

        private static float DistanceFromDanger(RivalWorld world, Vector3 point)
        {
            Vector3[] enemies = world.Surroundings.Intel.KnownUnitPositions.ToArray();
            if (enemies.Length == 0)
            {
                return GroundDistance.Between(world.Surroundings.Map.PlayerEntry, point);
            }

            return enemies.Min(enemy => GroundDistance.Between(enemy, point));
        }
    }
}
