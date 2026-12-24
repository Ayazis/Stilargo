using System;
using System.Numerics;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>Something a soldier can kneel at and peek past, e.g. a shut door, a window or the corner of a house.</summary>
    public interface IPeekPlace
    {
        /// <summary>The storey it is on; 0 outdoors.</summary>
        int Floor { get; }

        /// <summary>Its middle at floor level.</summary>
        Vector3 Centre { get; }

        /// <summary>False while there is nothing to peek past, e.g. a shut door that was opened.</summary>
        bool CanPeek { get; }

        /// <summary>How far past the middle the view starts, so what is peeked past doesn't block it.</summary>
        float EyeAheadMetres { get; }

        /// <summary>Where someone coming from <paramref name="point"/> kneels.</summary>
        Vector3 KneelingSpot(Vector3 point, float standOffMetres);

        /// <summary>The way someone who came from <paramref name="point"/> looks, level and of length 1.</summary>
        Vector3 AheadFrom(Vector3 point);

        bool IsSeen(Func<Vector3, bool> isVisible);
    }
}
