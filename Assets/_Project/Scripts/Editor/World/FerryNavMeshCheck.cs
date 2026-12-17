using System;
using System.Collections.Generic;
using Stilargo.Core.City.CanalTown;
using Stilargo.Gameplay.City;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Editor.World
{
    /// <summary>Exercise the runtime ferry link on two isolated strips, west of the playable map.</summary>
    public static class FerryNavMeshCheck
    {
        private const float TestX = -100f;
        private const float QuaySize = 10f;
        private const float QuayHeight = 1f;
        private const float Half = 0.5f;

        public static void Check(CanalTownSettings town)
        {
            float north = town.CanalWidthCells * town.CellSizeMetres;
            Vector3 from = new Vector3(TestX, 0f, -QuaySize * Half);
            Vector3 to = new Vector3(TestX, 0f, north + QuaySize * Half);
            var strips = new List<NavMeshBuildSource> { Quay(from), Quay(to) };
            var bounds = new Bounds((from + to) * Half, new Vector3(QuaySize, QuaySize, north + 2 * QuaySize));
            NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(0);
            NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, strips, bounds, Vector3.zero, Quaternion.identity);
            NavMeshDataInstance instance = NavMesh.AddNavMeshData(data);
            var body = new GameObject("Ferry check") { hideFlags = HideFlags.HideAndDontSave };
            body.transform.position = to;
            CanalFerry ferry = body.AddComponent<CanalFerry>();
            try
            {
                ferry.Connect(town.Ferries, settings.agentTypeID, (0f, north));
                if (!Connected(from, to, NavMesh.AllAreas) || !Connected(to, from, NavMesh.AllAreas))
                {
                    throw new InvalidOperationException("The ferry must connect the two banks in both directions.");
                }

                if (Connected(from, to, NavMesh.AllAreas & ~CanalFerry.AreaMask))
                {
                    throw new InvalidOperationException("Mutants must stay on their own bank.");
                }
            }
            finally
            {
                ferry.Disconnect();
                UnityEngine.Object.DestroyImmediate(body);
                instance.Remove();
                UnityEngine.Object.DestroyImmediate(data);
            }
        }

        private static NavMeshBuildSource Quay(Vector3 top)
        {
            return new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = new Vector3(QuaySize, QuayHeight, QuaySize),
                transform = Matrix4x4.Translate(top + Vector3.down * (QuayHeight * Half)),
            };
        }

        private static bool Connected(Vector3 from, Vector3 to, int mask)
        {
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(from, to, mask, path) && path.status == NavMeshPathStatus.PathComplete;
        }
    }
}
