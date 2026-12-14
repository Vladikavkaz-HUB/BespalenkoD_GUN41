namespace Tactics
{
    public readonly struct Piece
    {
        public Side Side { get; }
        public PieceKind Kind { get; }

        public Piece(Side side, PieceKind kind = PieceKind.Man)
        {
            Side = side;
            Kind = kind;
        }
    }
}
