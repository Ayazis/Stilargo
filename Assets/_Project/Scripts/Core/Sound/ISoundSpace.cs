using System.Numerics;

namespace Stilargo.Core.Sound
{
    /// <summary>The place a sound travels through: a grid to spread over and what stands in the way.</summary>
    public interface ISoundSpace
    {
        /// <summary>A corner of the grid. Walls lie on its cell edges, so no cell is half in one room and half in the next.</summary>
        Vector3 GridOrigin { get; }

        float CellMetres { get; }

        int StoreyCount { get; }

        int StoreyAt(Vector3 point);

        /// <summary>The height of a storey's floor.</summary>
        float HeightOf(int storey);

        /// <summary>What stands between two points on the same storey.</summary>
        SoundBarrier Between(Vector3 from, Vector3 to);

        /// <summary>Whether stairs or a hole in the floor open <paramref name="point"/> to the storey right above or below.</summary>
        bool IsOpenTo(Vector3 point, int otherStorey);
    }
}
