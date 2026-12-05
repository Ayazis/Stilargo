using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// Removes z-fighting from kitbashed models: faces of different materials that lie in one plane and overlap
    /// flicker against each other on screen. The larger surface of the plane (mortar, plaster, a wall) moves back a few
    /// millimetres behind the smaller details on it (bricks, plaques, ironwork), as real mortar sits behind its bricks.
    /// A face that then lands on another layer is moved back again, for a few passes. Exact duplicate faces are dropped,
    /// keeping the detail's copy.
    /// </summary>
    public static class CoplanarFaceFix
    {
        /// <summary>How far a background face moves back per step behind the details on it.</summary>
        public const float RecessMetres = 0.003f;

        private const int MaxPasses = 4;
        private const float OverlapToleranceMetres = 0.0005f;
        private const float PositionSteps = 10000f;
        private const float GridCellMetres = 0.5f;

        /// <summary>Fixes the mesh in place; returns how many faces were dropped and how many moved back.</summary>
        public static (int DuplicatesRemoved, int FacesRecessed) Apply(Mesh mesh)
        {
            Vector3[] positions = mesh.vertices;
            List<CoplanarFace> faces = ReadFaces(mesh, positions);
            var index = new PlaneIndex(RecessMetres);
            foreach (CoplanarFace face in faces)
            {
                if (!face.IsDegenerate)
                {
                    index.Add(face);
                }
            }

            int removed = 0;
            foreach (FacePlane plane in index.Planes)
            {
                removed += RemoveDuplicates(plane, positions, index);
            }

            RecessUntilSeparated(new List<FacePlane>(index.Planes), positions, index);
            int recessed = faces.FindAll(face => face.IsRecessed && !face.IsRemoved).Count;
            if (removed > 0 || recessed > 0)
            {
                Write(mesh, faces);
            }

            return (removed, recessed);
        }

        // A face moved back may land on another layer behind it, so after each pass only the planes that received
        // moved faces are checked again.
        private static void RecessUntilSeparated(List<FacePlane> planes, Vector3[] positions, PlaneIndex index)
        {
            for (int pass = 0; pass < MaxPasses && planes.Count > 0; pass++)
            {
                var moved = new List<CoplanarFace>();
                foreach (FacePlane plane in planes)
                {
                    moved.AddRange(RecessBackgrounds(plane, positions));
                }

                var touched = new HashSet<FacePlane>();
                foreach (CoplanarFace face in moved)
                {
                    touched.Add(index.Refile(face));
                }

                planes = new List<FacePlane>(touched);
            }
        }

        private static List<CoplanarFace> ReadFaces(Mesh mesh, Vector3[] positions)
        {
            var faces = new List<CoplanarFace>();
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                int[] triangles = mesh.GetTriangles(submesh);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    var face = new CoplanarFace(submesh, triangles[i], triangles[i + 1], triangles[i + 2]);
                    Vector3 a = positions[face.A];
                    Vector3 cross = Vector3.Cross(positions[face.B] - a, positions[face.C] - a);
                    face.Area = cross.magnitude * 0.5f;
                    if (!face.IsDegenerate)
                    {
                        face.Normal = cross.normalized;
                        face.Centroid = (a + positions[face.B] + positions[face.C]) / 3f;
                    }

                    faces.Add(face);
                }
            }

            return faces;
        }

        private static Dictionary<int, float> AreaBySubmesh(List<CoplanarFace> faces)
        {
            var areas = new Dictionary<int, float>();
            foreach (CoplanarFace face in faces)
            {
                areas[face.Submesh] = (areas.TryGetValue(face.Submesh, out float area) ? area : 0f) + face.Area;
            }

            return areas;
        }

        // Of two faces, the one whose material covers more of the plane is the background.
        private static bool IsBackgroundOf(CoplanarFace face, CoplanarFace other, Dictionary<int, float> areaBySubmesh)
        {
            float area = areaBySubmesh[face.Submesh];
            float otherArea = areaBySubmesh[other.Submesh];
            return area > otherArea || (area == otherArea && face.Submesh > other.Submesh);
        }

        private static int RemoveDuplicates(FacePlane plane, Vector3[] positions, PlaneIndex index)
        {
            Dictionary<int, float> areaBySubmesh = AreaBySubmesh(plane.Faces);
            var kept = new Dictionary<(long, long, long, long, long, long, long, long, long), CoplanarFace>();
            var duplicates = new List<CoplanarFace>();
            foreach (CoplanarFace face in plane.Faces)
            {
                var corners = CornerKey(face, positions);
                if (!kept.TryGetValue(corners, out CoplanarFace first))
                {
                    kept.Add(corners, face);
                    continue;
                }

                CoplanarFace background = IsBackgroundOf(face, first, areaBySubmesh) ? face : first;
                background.IsRemoved = true;
                duplicates.Add(background);
                kept[corners] = background == first ? face : first;
            }

            foreach (CoplanarFace duplicate in duplicates)
            {
                index.Remove(duplicate);
            }

            return duplicates.Count;
        }

        // The face's corners rounded and sorted, so the same triangle matches whatever corner it starts at.
        private static (long, long, long, long, long, long, long, long, long) CornerKey(CoplanarFace face, Vector3[] positions)
        {
            var corners = new List<(long X, long Y, long Z)> { Rounded(positions[face.A]), Rounded(positions[face.B]), Rounded(positions[face.C]) };
            corners.Sort();
            return (corners[0].X, corners[0].Y, corners[0].Z, corners[1].X, corners[1].Y, corners[1].Z, corners[2].X, corners[2].Y, corners[2].Z);
        }

        private static (long X, long Y, long Z) Rounded(Vector3 position)
        {
            return ((long)Mathf.Round(position.x * PositionSteps), (long)Mathf.Round(position.y * PositionSteps), (long)Mathf.Round(position.z * PositionSteps));
        }

        // Faces go into the cells of a grid over the plane that their bounds cover, and only faces sharing a cell are
        // compared, so a plane with tens of thousands of faces is not tested pair by pair.
        // Each background face moves back at most one step per pass.
        private static List<CoplanarFace> RecessBackgrounds(FacePlane plane, Vector3[] positions)
        {
            Dictionary<int, float> areaBySubmesh = AreaBySubmesh(plane.Faces);
            var moved = new List<CoplanarFace>();
            if (areaBySubmesh.Count < 2)
            {
                return moved;
            }

            var shapes = new PlanarTriangle[plane.Faces.Count];
            var cells = new Dictionary<(int, int), List<int>>();
            for (int i = 0; i < shapes.Length; i++)
            {
                CoplanarFace face = plane.Faces[i];
                shapes[i] = PlanarTriangle.InPlane(plane.Normal, positions[face.A], positions[face.B], positions[face.C]);
                AddToCells(cells, shapes[i], i);
            }

            var tested = new HashSet<long>();
            var movedThisPass = new HashSet<CoplanarFace>();
            foreach (List<int> cell in cells.Values)
            {
                for (int i = 0; i < cell.Count; i++)
                {
                    for (int j = i + 1; j < cell.Count; j++)
                    {
                        CoplanarFace face = plane.Faces[cell[i]];
                        CoplanarFace other = plane.Faces[cell[j]];
                        if (face.Submesh == other.Submesh || !tested.Add(PairKey(cell[i], cell[j], shapes.Length)))
                        {
                            continue;
                        }

                        if (!shapes[cell[i]].Overlaps(shapes[cell[j]], OverlapToleranceMetres))
                        {
                            continue;
                        }

                        CoplanarFace background = IsBackgroundOf(face, other, areaBySubmesh) ? face : other;
                        if (movedThisPass.Add(background))
                        {
                            background.RecessSteps++;
                            moved.Add(background);
                        }
                    }
                }
            }

            return moved;
        }

        // Bounds are shrunk by the overlap tolerance, so faces that only touch at a cell border do not share it.
        private static void AddToCells(Dictionary<(int, int), List<int>> cells, PlanarTriangle shape, int index)
        {
            int minX = Mathf.FloorToInt((shape.MinX + OverlapToleranceMetres) / GridCellMetres);
            int maxX = Mathf.FloorToInt((shape.MaxX - OverlapToleranceMetres) / GridCellMetres);
            int minY = Mathf.FloorToInt((shape.MinY + OverlapToleranceMetres) / GridCellMetres);
            int maxY = Mathf.FloorToInt((shape.MaxY - OverlapToleranceMetres) / GridCellMetres);
            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    if (!cells.TryGetValue((x, y), out List<int> cell))
                    {
                        cell = new List<int>();
                        cells.Add((x, y), cell);
                    }

                    cell.Add(index);
                }
            }
        }

        private static long PairKey(int first, int second, int count)
        {
            return ((long)Mathf.Min(first, second) * count) + Mathf.Max(first, second);
        }

        // Moved faces get their own vertex copies, so the faces they shared corners with stay where they were.
        private static void Write(Mesh mesh, List<CoplanarFace> faces)
        {
            var vertices = new VertexCopies(mesh);
            var trianglesBySubmesh = new List<int>[mesh.subMeshCount];
            for (int submesh = 0; submesh < trianglesBySubmesh.Length; submesh++)
            {
                trianglesBySubmesh[submesh] = new List<int>();
            }

            foreach (CoplanarFace face in faces)
            {
                if (face.IsRemoved)
                {
                    continue;
                }

                if (face.IsRecessed)
                {
                    Vector3 back = -face.Normal * (RecessMetres * face.RecessSteps);
                    face.A = vertices.AddMovedCopy(face.A, back);
                    face.B = vertices.AddMovedCopy(face.B, back);
                    face.C = vertices.AddMovedCopy(face.C, back);
                }

                trianglesBySubmesh[face.Submesh].Add(face.A);
                trianglesBySubmesh[face.Submesh].Add(face.B);
                trianglesBySubmesh[face.Submesh].Add(face.C);
            }

            // Writing new vertex data resets the sub-meshes, so their count is set again before the triangles.
            mesh.indexFormat = IndexFormat.UInt32;
            vertices.WriteTo(mesh);
            mesh.subMeshCount = trianglesBySubmesh.Length;
            for (int submesh = 0; submesh < trianglesBySubmesh.Length; submesh++)
            {
                mesh.SetTriangles(trianglesBySubmesh[submesh], submesh, false);
            }
        }
    }
}
