namespace Stilargo.Core.Fog
{
    public interface IVisionSource
    {
        WorldPoint Position { get; }

        float VisionRadius { get; }

        /// <summary>Height of the eyes above the ground in metres; obstacles at least this tall block the view.</summary>
        float EyeHeightMetres { get; }

        /// <summary>Whether the source looks towards a point at all; most sources look all round.</summary>
        bool Covers(WorldPoint point) => true;
    }
}
