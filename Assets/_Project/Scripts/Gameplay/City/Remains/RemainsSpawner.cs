using System;
using System.Collections.Generic;
using Stilargo.Core.City.Remains;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.City.Remains
{
    /// <summary>
    /// Stands the planned remains in the town. They have no colliders, so they never catch a click meant for the street;
    /// a blocking one cuts its footprint out of the finished NavMesh.
    /// </summary>
    public sealed class RemainsSpawner
    {
        private readonly RemainsCatalogue _catalogue;
        private readonly Transform _parent;
        private readonly float _waterLevelMetres;

        /// <param name="waterLevelMetres">Height of the canal's water, where the remains in it lie.</param>
        public RemainsSpawner(RemainsCatalogue catalogue, Transform parent, float waterLevelMetres)
        {
            if (catalogue == null || parent == null)
            {
                throw new ArgumentNullException(catalogue == null ? nameof(catalogue) : nameof(parent));
            }

            _catalogue = catalogue;
            _parent = parent;
            _waterLevelMetres = waterLevelMetres;
        }

        public void Place(IEnumerable<RemainsSpot> spots)
        {
            foreach (RemainsSpot spot in spots ?? throw new ArgumentNullException(nameof(spots)))
            {
                RemainsModel model = _catalogue.Find(spot.Model);
                float height = spot.Group.Place == RemainsPlace.CanalBank ? _waterLevelMetres : spot.Pose.HeightMetres;
                GameObject remains = Stand(model, new Vector3(spot.Pose.X, height, spot.Pose.Z), spot.Pose.YawDegrees);
                if (spot.Group.IsBlocking)
                {
                    Block(remains, model.Bounds);
                }
            }
        }

        public GameObject Stand(RemainsModel model, Vector3 foot, float yawDegrees)
        {
            return UnityEngine.Object.Instantiate(model.Prefab, foot, Quaternion.Euler(0f, yawDegrees, 0f), _parent);
        }

        private static void Block(GameObject remains, Bounds bounds)
        {
            var obstacle = remains.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = bounds.center;
            obstacle.size = bounds.size;
            obstacle.carving = true;
        }
    }
}
