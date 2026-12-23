using System;
using System.Collections.Generic;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// One of the shapes a floor model can have rotted through in, and the part of the model it takes up. The areas are
    /// those of <c>docs/start-house-model-contract.md</c>.
    /// </summary>
    public sealed class FloorHoleShape
    {
        private const float ModelWidthMetres = 3f;
        private const float ModelDepthMetres = 2f;

        private readonly (float West, float South) _min;
        private readonly (float East, float North) _max;

        private FloorHoleShape(int index, (float West, float South) min, (float East, float North) max)
        {
            Index = index;
            _min = min;
            _max = max;
        }

        /// <summary>In the order of the models.</summary>
        public static IReadOnlyList<FloorHoleShape> All { get; } = Array.AsReadOnly(new[]
        {
            new FloorHoleShape(0, (-1.1f, -0.75f), (0.35f, 0.6f)),
            new FloorHoleShape(1, (-0.8f, 0.2f), (1.05f, 0.65f)),
            new FloorHoleShape(2, (0.35f, -0.7f), (0.95f, -0.35f)),
            new FloorHoleShape(3, (0.05f, -0.25f), (1.1f, 0.8f)),
            new FloorHoleShape(4, (-1.05f, 0.3f), (-0.5f, 0.8f)),
            new FloorHoleShape(5, (-1.1f, -0.8f), (0.45f, -0.5f))
        });

        public int Index { get; }

        /// <summary>Where the hole lies in a floor model that covers <paramref name="model"/>.</summary>
        public FloorArea In(FloorArea model)
        {
            float east = (model.East - model.West) / ModelWidthMetres;
            float north = (model.North - model.South) / ModelDepthMetres;
            return new FloorArea(
                (model.MiddleEast + (_min.West * east), model.MiddleNorth + (_min.South * north)),
                (model.MiddleEast + (_max.East * east), model.MiddleNorth + (_max.North * north)));
        }
    }
}
