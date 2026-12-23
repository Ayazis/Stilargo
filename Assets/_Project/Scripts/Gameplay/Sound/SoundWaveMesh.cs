using System;
using System.Collections.Generic;
using Stilargo.Core.Sound;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Gameplay.Sound
{
    /// <summary>
    /// The ground one sound and its echoes reached, as a mesh that knows for every cell which point the sound spread
    /// from and which way it was headed. The shader runs the waves over it for as long as the sound lasts, so nothing
    /// has to be rebuilt.
    /// </summary>
    public sealed class SoundWaveMesh : IDisposable
    {
        private const float Half = 0.5f;
        private const float FloorLiftMetres = 0.08f;
        private const float FullStrength = 1f;
        private const float EchoStrength = 0.5f;

        private static readonly List<Vector3> Corners = new List<Vector3>();
        // From where it spreads (x, z), after how many metres, and the range left at the corner.
        private static readonly List<Vector4> Origins = new List<Vector4>();
        // Which way it was headed (x, z) and how strongly it is drawn.
        private static readonly List<Vector3> Headings = new List<Vector3>();
        private static readonly List<int> Triangles = new List<int>();

        public SoundWaveMesh()
        {
            Mesh = new Mesh { name = "Sound wave", indexFormat = IndexFormat.UInt32 };
            Mesh.MarkDynamic();
        }

        public Mesh Mesh { get; }

        public float RadiusMetres { get; private set; }

        public float AgeSeconds { get; private set; }

        /// <summary>How loud the source is from moment to moment.</summary>
        public LoudnessTrack Loudness { get; } = new LoudnessTrack();

        public System.Numerics.Vector3 Source { get; private set; }

        /// <summary>The spot its recording plays from; null for a noise without one.</summary>
        public System.Numerics.Vector3? RecordingPoint { get; private set; }

        /// <summary>Starts a new wave; storeys above <paramref name="topStorey"/> are cut away in the view and left out.</summary>
        public void Restart(SoundWave wave, IReadOnlyList<SoundEcho> echoes, int topStorey)
        {
            RadiusMetres = wave.RadiusMetres;
            AgeSeconds = 0f;
            Source = wave.Source;
            RecordingPoint = null;
            Loudness.Clear();
            Corners.Clear();
            Origins.Clear();
            Headings.Clear();
            Triangles.Clear();
            for (int cell = 0; cell < wave.CellCount; cell++)
            {
                if (wave.StoreyOf(cell) <= topStorey)
                {
                    AddCell(wave, wave.CentreOf(cell), wave.OriginIn(cell), FullStrength);
                }
            }

            foreach (SoundEcho echo in echoes)
            {
                AddCell(wave, echo.Centre, echo.Mirrored, EchoStrength);
            }

            Mesh.Clear();
            Mesh.SetVertices(Corners);
            Mesh.SetUVs(0, Origins);
            Mesh.SetUVs(1, Headings);
            Mesh.SetTriangles(Triangles, 0, false);
        }

        /// <summary>Follows a recording that starts playing now.</summary>
        public void Follow(PlayedSound played)
        {
            RecordingPoint = played.Point;
            Loudness.Mix(played.Loudness, AgeSeconds);
        }

        /// <summary>Shows a noise no recording was played for as a short thud.</summary>
        public void ShowAsPulse(LoudnessTrack pulse)
        {
            Loudness.Mix(pulse, AgeSeconds);
        }

        public void Age(float seconds)
        {
            AgeSeconds += seconds;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(Mesh);
        }

        private static void AddCell(SoundWave wave, System.Numerics.Vector3 cell, SoundOrigin origin, float strength)
        {
            int first = Corners.Count;
            Vector3 centre = cell.ToUnity();
            float reach = wave.CellMetres * Half;
            var heading = new Vector3(origin.Heading.X, origin.Heading.Y, strength);
            AddCorner(wave, origin, heading, centre + new Vector3(-reach, 0f, -reach));
            AddCorner(wave, origin, heading, centre + new Vector3(-reach, 0f, reach));
            AddCorner(wave, origin, heading, centre + new Vector3(reach, 0f, reach));
            AddCorner(wave, origin, heading, centre + new Vector3(reach, 0f, -reach));
            AddTriangle(first, first + 1, first + 2);
            AddTriangle(first, first + 2, first + 3);
        }

        private static void AddCorner(SoundWave wave, SoundOrigin origin, Vector3 heading, Vector3 corner)
        {
            float rangeLeft = wave.SampleFrom(origin, corner.ToNumerics()).RangeLeftMetres;
            Corners.Add(corner + (Vector3.up * FloorLiftMetres));
            Origins.Add(new Vector4(origin.Position.X, origin.Position.Z, origin.Sample.TravelledMetres, rangeLeft));
            Headings.Add(heading);
        }

        private static void AddTriangle(int a, int b, int c)
        {
            Triangles.Add(a);
            Triangles.Add(b);
            Triangles.Add(c);
        }
    }
}
