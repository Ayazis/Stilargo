namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>A door or window cut into a wall line, <see cref="Offset"/> cells from its start.</summary>
    public readonly struct WallOpening
    {
        public WallOpening(int offset, int width, WallPieceKind kind)
        {
            Offset = offset;
            Width = width;
            Kind = kind;
        }

        public int Offset { get; }

        public int Width { get; }

        public WallPieceKind Kind { get; }

        public int End => Offset + Width;
    }
}
