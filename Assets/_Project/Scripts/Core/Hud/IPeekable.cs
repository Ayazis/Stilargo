using Stilargo.Core.Interiors.Doors;

namespace Stilargo.Core.Hud
{
    /// <summary>Something under the pointer that a soldier can peek past.</summary>
    public interface IPeekable
    {
        /// <summary>Null when it can't be peeked past at all.</summary>
        IPeekPlace PeekPlace { get; }
    }
}
