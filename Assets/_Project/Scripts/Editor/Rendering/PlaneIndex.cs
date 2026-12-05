using System.Collections.Generic;
using UnityEngine;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// Sorts faces into planes. Facings within half a degree share one normal, and every face's distance is measured
    /// along that shared normal: measured along its own slightly different normal, a face metres from the origin would
    /// seem centimetres off a plane it actually lies in.
    /// </summary>
    internal sealed class PlaneIndex
    {
        private const float NormalBucket = 0.01f;
        private const float DistanceBucketMetres = 0.005f;
        private const float MinSameFacingDot = 0.99996f;
        private const float PlaneToleranceMetres = 0.0005f;

        private readonly float _recessMetres;
        private readonly Dictionary<(int, int, int), List<int>> _facingsByBucket = new Dictionary<(int, int, int), List<int>>();
        private readonly List<Vector3> _facings = new List<Vector3>();
        private readonly Dictionary<(int, int), List<FacePlane>> _planes = new Dictionary<(int, int), List<FacePlane>>();

        public PlaneIndex(float recessMetres)
        {
            _recessMetres = recessMetres;
        }

        public List<FacePlane> Planes { get; } = new List<FacePlane>();

        /// <summary>Files a face that is not in any plane yet.</summary>
        public void Add(CoplanarFace face)
        {
            face.Facing = FacingOf(face.Normal);
            face.PlaneDistance = Vector3.Dot(_facings[face.Facing], face.Centroid);
            File(face);
        }

        /// <summary>Files a face again after it moved back; returns the plane it now lies in.</summary>
        public FacePlane Refile(CoplanarFace face)
        {
            face.Plane.Faces.Remove(face);
            return File(face);
        }

        public void Remove(CoplanarFace face)
        {
            face.Plane.Faces.Remove(face);
        }

        private FacePlane File(CoplanarFace face)
        {
            float distance = face.PlaneDistance - (_recessMetres * face.RecessSteps);
            int bucket = Mathf.RoundToInt(distance / DistanceBucketMetres);
            FacePlane plane = FindPlane(face.Facing, bucket, distance) ?? AddPlane(face.Facing, bucket, distance);
            plane.Faces.Add(face);
            face.Plane = plane;
            return plane;
        }

        private FacePlane FindPlane(int facing, int bucket, float distance)
        {
            for (int offset = -1; offset <= 1; offset++)
            {
                if (!_planes.TryGetValue((facing, bucket + offset), out List<FacePlane> candidates))
                {
                    continue;
                }

                foreach (FacePlane plane in candidates)
                {
                    if (Mathf.Abs(plane.Distance - distance) <= PlaneToleranceMetres)
                    {
                        return plane;
                    }
                }
            }

            return null;
        }

        private FacePlane AddPlane(int facing, int bucket, float distance)
        {
            var plane = new FacePlane(_facings[facing], distance);
            if (!_planes.TryGetValue((facing, bucket), out List<FacePlane> inBucket))
            {
                inBucket = new List<FacePlane>();
                _planes.Add((facing, bucket), inBucket);
            }

            inBucket.Add(plane);
            Planes.Add(plane);
            return plane;
        }

        private int FacingOf(Vector3 normal)
        {
            (int X, int Y, int Z) bucket = (Mathf.RoundToInt(normal.x / NormalBucket), Mathf.RoundToInt(normal.y / NormalBucket), Mathf.RoundToInt(normal.z / NormalBucket));
            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    for (int z = -1; z <= 1; z++)
                    {
                        if (!_facingsByBucket.TryGetValue((bucket.X + x, bucket.Y + y, bucket.Z + z), out List<int> facings))
                        {
                            continue;
                        }

                        foreach (int facing in facings)
                        {
                            if (Vector3.Dot(_facings[facing], normal) >= MinSameFacingDot)
                            {
                                return facing;
                            }
                        }
                    }
                }
            }

            _facings.Add(normal);
            if (!_facingsByBucket.TryGetValue(bucket, out List<int> inBucket))
            {
                inBucket = new List<int>();
                _facingsByBucket.Add(bucket, inBucket);
            }

            inBucket.Add(_facings.Count - 1);
            return _facings.Count - 1;
        }
    }
}
