using System;
using System.Collections.Generic;

namespace Tactics
{
    public sealed class BoardState
    {
        public const int Width = 8;
        public const int Count = Width * Width;

        private static readonly (int X, int Z)[] Diagonals = { (-1, -1), (-1, 1), (1, -1), (1, 1) };
        private readonly Piece?[] pieces = new Piece?[Count];

        public Piece? this[int square] => pieces[square];

        public static int Square(int x, int z) =>
            x >= 0 && x < Width && z >= 0 && z < Width ? z * Width + x : -1;

        public static bool IsDark(int square) => (square % Width + square / Width) % 2 == 0;

        public void SetInitialPosition()
        {
            Array.Clear(pieces, 0, Count);
            for (int square = 0; square < Count; square++)
            {
                int row = square / Width;
                if (!IsDark(square))
                    continue;

                if (row < 3)
                    pieces[square] = new Piece(Side.Ivory);
                else if (row >= 5)
                    pieces[square] = new Piece(Side.Charcoal);
            }
        }

        public void GetLegalMoves(Side side, List<Move> moves, int chainOrigin = -1)
        {
            moves.Clear();
            if (chainOrigin >= 0)
            {
                AddMoves(chainOrigin, side, moves, capturesOnly: true);
                return;
            }

            for (int square = 0; square < Count; square++)
                AddMoves(square, side, moves, capturesOnly: false);

            if (moves.Exists(move => move.IsCapture))
                moves.RemoveAll(move => !move.IsCapture);
        }

        public Piece Apply(Move move)
        {
            Piece piece = pieces[move.From].Value;
            pieces[move.From] = null;
            if (move.IsCapture)
                pieces[move.Captured] = null;

            int promotionRow = piece.Side == Side.Ivory ? Width - 1 : 0;
            if (move.To / Width == promotionRow)
                piece = new Piece(piece.Side, PieceKind.King);
            pieces[move.To] = piece;
            return piece;
        }

        internal void SetPosition(params (int Square, Piece Piece)[] position)
        {
            Array.Clear(pieces, 0, Count);
            foreach (var entry in position)
                pieces[entry.Square] = entry.Piece;
        }

        private void AddMoves(int from, Side side, List<Move> moves, bool capturesOnly)
        {
            if (!(pieces[from] is Piece piece) || piece.Side != side)
                return;

            int x = from % Width;
            int z = from / Width;
            foreach (var (dx, dz) in Diagonals)
            {
                if (piece.Kind == PieceKind.King)
                    AddKingMoves(from, x, z, dx, dz, side, moves, capturesOnly);
                else
                    AddManMoves(from, x, z, dx, dz, side, moves, capturesOnly);
            }
        }

        private void AddManMoves(int from, int x, int z, int dx, int dz, Side side, List<Move> moves,
            bool capturesOnly)
        {
            int next = Square(x + dx, z + dz);
            if (next < 0)
                return;

            if (!(pieces[next] is Piece neighbor))
            {
                int forward = side == Side.Ivory ? 1 : -1;
                if (!capturesOnly && dz == forward)
                    moves.Add(new Move(from, next));
                return;
            }

            if (neighbor.Side != side)
                AddCapture(from, next, Square(x + 2 * dx, z + 2 * dz), moves);
        }

        private void AddKingMoves(int from, int x, int z, int dx, int dz, Side side, List<Move> moves,
            bool capturesOnly)
        {
            for (int distance = 1; distance < Width; distance++)
            {
                int next = Square(x + distance * dx, z + distance * dz);
                if (next < 0)
                    return;

                if (pieces[next] is Piece neighbor)
                {
                    if (neighbor.Side != side)
                        AddCapture(from, next, Square(x + (distance + 1) * dx, z + (distance + 1) * dz), moves);
                    return;
                }

                if (!capturesOnly)
                    moves.Add(new Move(from, next));
            }
        }

        private void AddCapture(int from, int captured, int landing, List<Move> moves)
        {
            if (landing >= 0 && !pieces[landing].HasValue)
                moves.Add(new Move(from, landing, captured));
        }
    }
}
