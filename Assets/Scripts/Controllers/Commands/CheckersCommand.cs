using System.Collections.Generic;

namespace Tactics
{
    public sealed class CheckersCommand : IGameplayCommand
    {
        private readonly Battlefield field;
        private readonly PlayerController player;
        private readonly BoardHud hud;
        private readonly List<Move> moves = new List<Move>(32);
        private int selected = -1;
        private int chainOrigin = -1;
        private Move? pending;

        public Side CurrentSide { get; private set; } = Side.Ivory;
        public GameStatus Status { get; private set; }
        public int Turn { get; private set; } = 1;
        internal int SelectedSquare => selected;

        public CheckersCommand(Battlefield field, PlayerController player, BoardHud hud)
        {
            this.field = field;
            this.player = player;
            this.hud = hud;
            RefreshTurn();
        }

        public void Interact(Cell cell)
        {
            if (player.IsAnimating)
                return;

            int square = cell.Square;
            foreach (Move move in moves)
            {
                if (move.From == selected && move.To == square)
                {
                    pending = move;
                    RefreshView();
                    return;
                }
            }

            if (chainOrigin >= 0)
                return;

            if (moves.Exists(move => move.From == square))
            {
                selected = square;
                pending = null;
                RefreshView();
            }
        }

        public void Cancel()
        {
            if (player.IsAnimating)
                return;
            if (pending.HasValue)
                pending = null;
            else if (chainOrigin < 0)
                selected = -1;
            RefreshView();
        }

        public void Confirm()
        {
            if (player.IsAnimating || !pending.HasValue)
                return;

            Move move = pending.Value;
            player.Play(field, move, CompleteMove);
            RefreshView();
        }

        private void CompleteMove(Move move)
        {
            pending = null;
            if (move.IsCapture)
            {
                field.Position.GetLegalMoves(CurrentSide, moves, move.To);
                if (moves.Count > 0)
                {
                    chainOrigin = move.To;
                    selected = move.To;
                    RefreshView();
                    return;
                }
            }

            CurrentSide = CurrentSide == Side.Ivory ? Side.Charcoal : Side.Ivory;
            Turn++;
            RefreshTurn();
        }

        internal void RefreshTurn()
        {
            selected = -1;
            chainOrigin = -1;
            pending = null;
            field.Position.GetLegalMoves(CurrentSide, moves);
            RefreshView();
        }

        private void RefreshView()
        {
            bool captureRequired = moves.Count > 0 && moves[0].IsCapture;
            Status = player.IsAnimating ? GameStatus.Animating
                : pending.HasValue ? GameStatus.Confirm
                : selected >= 0 ? GameStatus.Destination
                : GameStatus.Select;
            field.Highlight(moves, selected, pending?.To ?? -1, captureRequired);
            hud.ShowTurn(CurrentSide, Turn, Status, moves.Count > 0, captureRequired, chainOrigin >= 0);
        }
    }
}
