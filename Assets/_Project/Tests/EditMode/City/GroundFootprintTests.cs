using System;
using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.City;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class GroundFootprintTests
    {
        // Points every 20 cm along the four walls of a 4 x 3 m building, each nudged by up to 1 cm (stones sit off true).
        private static List<(float X, float Z)> Walls()
        {
            var points = new List<(float X, float Z)>();
            var random = new Random(3);
            float Nudge() => (float)(random.NextDouble() - 0.5) * 0.02f;
            for (float along = 0f; along <= 4f; along += 0.2f)
            {
                points.Add((along, Nudge()));
                points.Add((along, 3f + Nudge()));
            }

            for (float along = 0f; along <= 3f; along += 0.2f)
            {
                points.Add((Nudge(), along));
                points.Add((4f + Nudge(), along));
            }

            return points;
        }

        [Test]
        public void Find_TheWallLines()
        {
            Footprint footprint = GroundFootprint.Find(Walls());

            Assert.AreEqual(0f, footprint.MinX, 0.02f);
            Assert.AreEqual(4f, footprint.MaxX, 0.02f);
            Assert.AreEqual(0f, footprint.MinZ, 0.02f);
            Assert.AreEqual(3f, footprint.MaxZ, 0.02f);
        }

        [Test]
        public void Find_IgnoresADoorstepAndADrainpipeStickingOut()
        {
            List<(float X, float Z)> points = Walls();
            for (int k = 0; k < 8; k++)
            {
                points.Add((1.5f + (k * 0.1f), -0.36f));
            }

            points.Add((3.9f, -0.12f));
            points.Add((3.95f, -0.12f));

            Assert.AreEqual(0f, GroundFootprint.Find(points).MinZ, 0.02f);
        }

        [Test]
        public void Find_TooFewPointsForAWall_Throws()
        {
            var points = new List<(float X, float Z)> { (0f, 0f), (1f, 1f) };

            Assert.Throws<ArgumentException>(() => GroundFootprint.Find(points));
        }

        [Test]
        public void TryFind_FindsTheSameWallLinesAsFind()
        {
            Assert.IsTrue(GroundFootprint.TryFind(Walls(), out Footprint footprint));
            Assert.AreEqual(GroundFootprint.Find(Walls()).MinX, footprint.MinX);
            Assert.AreEqual(GroundFootprint.Find(Walls()).MaxZ, footprint.MaxZ);
        }

        [Test]
        public void TryFind_NoWallsAsUnderATree_IsFalse()
        {
            var trunk = new List<(float X, float Z)>();
            for (int k = 0; k < 12; k++)
            {
                double angle = k * Math.PI / 6;
                trunk.Add(((float)Math.Cos(angle) * 0.3f, (float)Math.Sin(angle) * 0.3f));
            }

            Assert.IsFalse(GroundFootprint.TryFind(trunk, out _));
        }

        [Test]
        public void TryFind_OneLineOnly_IsFalse()
        {
            var line = new List<(float X, float Z)>();
            for (int k = 0; k < 20; k++)
            {
                line.Add((0f, k * 0.1f));
            }

            Assert.IsFalse(GroundFootprint.TryFind(line, out _));
        }

        [Test]
        public void Footprint_NeedsMaxAboveMin()
        {
            Assert.Throws<ArgumentException>(() => new Footprint(1f, 0f, 1f, 2f));
        }
    }
}
