using System;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Fog;

namespace Stilargo.Tests.EditMode.Fog
{
    public sealed class FogMaskFeatherTests
    {
        [Test]
        public void DiagonalEdge_HalfOpacityContourAdvancesEvenlyAcrossStairSteps()
        {
            const int width = 32;
            const int height = 24;
            const float slope = 1f / 3f;
            var mask = new Vector4[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    mask[y * width + x] = x < 12f + (y * slope) ? Vector4.Zero : Vector4.One;
                }
            }

            new FogMaskFeather(width, height).Apply(mask);

            for (int y = 6; y < height - 5; y++)
            {
                float advance = EdgeOf(mask, width, y + 1) - EdgeOf(mask, width, y);
                Assert.That(advance, Is.EqualTo(slope).Within(0.06f), $"Contour step at row {y}");
            }
        }

        [Test]
        public void UniformMask_KeepsItsColourAndOpacityAtTheTextureBorders()
        {
            var colour = new Vector4(5f, 6f, 8f, 165f);
            var mask = new Vector4[15];
            Array.Fill(mask, colour);

            new FogMaskFeather(5, 3).Apply(mask);

            Assert.That(mask, Is.All.EqualTo(colour));
        }

        private static float EdgeOf(Vector4[] mask, int width, int y)
        {
            int row = y * width;
            for (int x = 1; x < width; x++)
            {
                float opacity = mask[row + x].W;
                if (opacity >= 0.5f)
                {
                    float previous = mask[row + x - 1].W;
                    return x - 1 + (0.5f - previous) / (opacity - previous);
                }
            }

            throw new InvalidOperationException("The test mask must have a fog edge on each row.");
        }
    }
}
