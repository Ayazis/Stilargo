using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>How much of the town's geometry is drawn: how coarse distant models may get and how far plants reach.</summary>
    public sealed class SceneDetail
    {
        public const float DefaultPlantDistancePercent = 100f;

        private const float LeastPlantDistancePercent = 10f;
        private const float PercentToShare = 0.01f;

        public SceneDetail(MeshDetail models, float plantDistancePercent)
        {
            if (!(plantDistancePercent >= LeastPlantDistancePercent) || plantDistancePercent > DefaultPlantDistancePercent)
            {
                throw new ArgumentOutOfRangeException(nameof(plantDistancePercent), plantDistancePercent, $"Must be between {LeastPlantDistancePercent} and {DefaultPlantDistancePercent}.");
            }

            Models = models ?? throw new ArgumentNullException(nameof(models));
            PlantDistancePercent = plantDistancePercent;
        }

        public static SceneDetail Default { get; } = new SceneDetail(MeshDetail.Default, DefaultPlantDistancePercent);

        public MeshDetail Models { get; }

        /// <summary>Share of their usual distances at which grass and climbers get coarser, lose their shadow and disappear.</summary>
        public float PlantDistanceShare => PlantDistancePercent * PercentToShare;

        public float PlantDistancePercent { get; }
    }
}
