using System;
using NUnit.Framework;
using Stilargo.Core.Fog;

namespace Stilargo.Tests.EditMode.Fog
{
    public sealed class SightLinesTests
    {
        private const int Size = 12;
        private const int WallX = 5;
        private const float LowHeightMetres = 3f;
        private const float HighHeightMetres = 6f;

        private SightLines _lines;

        [SetUp]
        public void SetUp()
        {
            var heights = new float[Size, Size];
            for (int y = 0; y < Size; y++)
            {
                heights[WallX, y] = y < Size / 2 ? LowHeightMetres : HighHeightMetres;
            }

            _lines = new SightLines(Size, Size, new HeightMapBlocker(heights));
        }

        [TestCase(0f, 0)]
        [TestCase(1.7f, 1)]
        [TestCase(3f, 1)]
        [TestCase(3.1f, 2)]
        [TestCase(6f, 2)]
        [TestCase(6.1f, 3)]
        public void EyeLevelOf_CountsTheDistinctHeightsBelowTheEyes(float eyeHeightMetres, int expected)
        {
            Assert.AreEqual(expected, _lines.EyeLevelOf(eyeHeightMetres));
        }

        [Test]
        public void IsClear_BlockedByAWallAsTallAsTheEyes()
        {
            int eyeLevel = _lines.EyeLevelOf(LowHeightMetres);

            Assert.IsFalse(_lines.IsClear(new FogCell(1, 2), new FogCell(9, 2), eyeLevel));
        }

        [Test]
        public void IsClear_OverAWallBelowTheEyes()
        {
            int eyeLevel = _lines.EyeLevelOf(LowHeightMetres + 1f);

            Assert.IsTrue(_lines.IsClear(new FogCell(1, 2), new FogCell(9, 2), eyeLevel));
            Assert.IsFalse(_lines.IsClear(new FogCell(1, 9), new FogCell(9, 9), eyeLevel));
        }

        [Test]
        public void IsClear_ShowsTheWallItself()
        {
            int eyeLevel = _lines.EyeLevelOf(VisionSettings.DefaultEyeHeightMetres);

            Assert.IsTrue(_lines.IsClear(new FogCell(1, 2), new FogCell(WallX, 2), eyeLevel));
        }

        [Test]
        public void IsClear_FromOffTheMap_SeesIn()
        {
            int eyeLevel = _lines.EyeLevelOf(VisionSettings.DefaultEyeHeightMetres);

            Assert.IsTrue(_lines.IsClear(new FogCell(-4, 2), new FogCell(3, 2), eyeLevel));
        }

        [Test]
        public void Constructor_RejectsNullBlocker()
        {
            Assert.Throws<ArgumentNullException>(() => new SightLines(Size, Size, null));
        }
    }
}
