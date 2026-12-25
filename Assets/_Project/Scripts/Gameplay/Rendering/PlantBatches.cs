using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Draws thousands of small plants without a game object each: the map is cut into squares, and every square in view
    /// draws its plants of a kind in one call, with a coarser mesh the further away it is.
    /// </summary>
    public sealed class PlantBatches : MonoBehaviour
    {
        private const float SquareMetres = 16f;
        private const int MostPerCall = 500;

        private readonly List<Batch> _batches = new List<Batch>();
        private readonly Plane[] _view = new Plane[6];
        private Camera _camera;
        private PlantDetail _detail;
        private GraphicsOptions _graphics;

        public void Construct(Camera view, PlantDetail detail, GraphicsOptions graphics)
        {
            _camera = view != null ? view : throw new ArgumentNullException(nameof(view));
            _detail = detail ?? throw new ArgumentNullException(nameof(detail));
            _graphics = graphics ?? throw new ArgumentNullException(nameof(graphics));
        }

        public int Count => _batches.Sum(batch => batch.Places.Length);

        public void Add(PlantKind kind, IEnumerable<Matrix4x4> places)
        {
            if (kind == null || places == null)
            {
                throw new ArgumentNullException(kind == null ? nameof(kind) : nameof(places));
            }

            foreach (IGrouping<Vector2Int, Matrix4x4> square in places.GroupBy(SquareOf))
            {
                Matrix4x4[] all = square.ToArray();
                for (int first = 0; first < all.Length; first += MostPerCall)
                {
                    _batches.Add(new Batch(kind, all.Skip(first).Take(MostPerCall).ToArray()));
                }
            }
        }

        private static Vector2Int SquareOf(Matrix4x4 place)
        {
            return new Vector2Int(Mathf.FloorToInt(place.m03 / SquareMetres), Mathf.FloorToInt(place.m23 / SquareMetres));
        }

        private void LateUpdate()
        {
            GeometryUtility.CalculateFrustumPlanes(_camera, _view);
            Vector3 eye = _camera.transform.position;
            // On a preset where plants reach less far, everything counts as further away than it is.
            float stretch = 1f / _graphics.Choices.Quality.Scene.PlantDistanceShare;
            foreach (Batch batch in _batches)
            {
                float distance = Mathf.Sqrt(batch.Bounds.SqrDistance(eye)) * stretch;
                if (distance > _detail.DrawDistanceMetres || !GeometryUtility.TestPlanesAABB(_view, batch.Bounds))
                {
                    continue;
                }

                Draw(batch, distance);
            }
        }

        private void Draw(Batch batch, float distance)
        {
            int level = Mathf.Min(_detail.LevelAt(distance), batch.Kind.Levels.Length - 1);
            Mesh mesh = batch.Kind.Levels[level];
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                var parameters = new RenderParams(batch.Kind.Materials[submesh])
                {
                    camera = _detail.IsMirrored ? null : _camera,
                    worldBounds = batch.Bounds,
                    receiveShadows = true,
                    shadowCastingMode = distance < _detail.ShadowDistanceMetres ? ShadowCastingMode.On : ShadowCastingMode.Off,
                    motionVectorMode = MotionVectorGenerationMode.Camera
                };
                Graphics.RenderMeshInstanced(parameters, mesh, submesh, batch.Places);
            }
        }

        private sealed class Batch
        {
            public Batch(PlantKind kind, Matrix4x4[] places)
            {
                Kind = kind;
                Places = places;
                Bounds mesh = kind.Levels[0].bounds;
                Bounds = InWorld(mesh, places[0]);
                foreach (Matrix4x4 place in places)
                {
                    Bounds.Encapsulate(InWorld(mesh, place));
                }
            }

            public PlantKind Kind { get; }

            public Matrix4x4[] Places { get; }

            public Bounds Bounds;

            private static Bounds InWorld(Bounds mesh, Matrix4x4 place)
            {
                return new Bounds(place.MultiplyPoint3x4(mesh.center), Vector3.one * (place.lossyScale.y * mesh.size.magnitude));
            }
        }
    }
}
