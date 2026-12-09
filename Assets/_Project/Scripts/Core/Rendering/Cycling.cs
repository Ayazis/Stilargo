using System.Collections.Generic;

namespace Stilargo.Core.Rendering
{
    /// <summary>Steps a menu choice to the next item of its list, wrapping round; an unknown current goes to the first.</summary>
    internal static class Cycling
    {
        public static T Next<T>(IReadOnlyList<T> items, T current)
        {
            for (int index = 0; index < items.Count; index++)
            {
                if (EqualityComparer<T>.Default.Equals(items[index], current))
                {
                    return items[(index + 1) % items.Count];
                }
            }

            return items[0];
        }
    }
}
