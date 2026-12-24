using System;
using System.Collections.Generic;
using Stilargo.Core.Mutants;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>The floor one mutant sees, as a fan of triangles around it, and how it is drawn.</summary>
    public sealed class SightConeMesh : IDisposable
    {
        private const float FloorLiftMetres = 0.07f;
        private const float FullExposure = 1f;

        private static readonly List<Vector3> Corners = new List<Vector3>();
        // How far each corner lies from the mutant (x, z).
        private static readonly List<Vector2> Offsets = new List<Vector2>();
        private static readonly List<int> Triangles = new List<int>();

        private MutantAlertSource _mutant;
        private float _refreshAt;

        public SightConeMesh()
        {
            Mesh = new Mesh { name = "Sight cone" };
            Mesh.MarkDynamic();
        }

        public Mesh Mesh { get; }

        public Color Color { get; private set; }

        /// <summary>How far it would notice someone who doesn't hide.</summary>
        public float RangeMetres { get; private set; }

        /// <summary>How far it would notice the nearest soldier, the way that soldier moves now.</summary>
        public float NoticedMetres { get; private set; }

        public bool NeedsRefresh(MutantAlertSource mutant, float now)
        {
            return _mutant != mutant || now >= _refreshAt;
        }

        /// <summary>Takes the shape of <paramref name="outline"/>, seen by <paramref name="mutant"/>, until <paramref name="refreshAt"/>.</summary>
        public void Rebuild(MutantAlertSource mutant, IReadOnlyList<System.Numerics.Vector3> outline, float refreshAt)
        {
            _mutant = mutant;
            _refreshAt = refreshAt;
            Corners.Clear();
            Offsets.Clear();
            Triangles.Clear();
            Vector3 eye = mutant.Position;
            float height = mutant.Feet.y + FloorLiftMetres;
            AddCorner(eye, eye, height);
            for (int i = 0; i < outline.Count; i++)
            {
                AddCorner(outline[i].ToUnity(), eye, height);
                Triangles.Add(0);
                Triangles.Add(1 + i);
                Triangles.Add(1 + ((i + 1) % outline.Count));
            }

            Mesh.Clear();
            Mesh.SetVertices(Corners);
            Mesh.SetUVs(0, Offsets);
            Mesh.SetTriangles(Triangles, 0, false);
        }

        /// <summary>Follows the mutant's mood and the nearest soldier's posture, which change between refreshes.</summary>
        public void Paint(Color color, float exposure)
        {
            Color = color;
            RangeMetres = _mutant.Senses.NoticeRangeMetres(FullExposure);
            NoticedMetres = _mutant.Senses.NoticeRangeMetres(exposure);
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(Mesh);
        }

        private static void AddCorner(Vector3 corner, Vector3 eye, float height)
        {
            Corners.Add(new Vector3(corner.x, height, corner.z));
            Offsets.Add(new Vector2(corner.x - eye.x, corner.z - eye.z));
        }
    }
}
