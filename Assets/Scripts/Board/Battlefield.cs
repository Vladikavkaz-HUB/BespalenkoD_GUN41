using System.Collections.Generic;
using UnityEngine;

namespace Tactics
{
    public sealed class Battlefield : MonoBehaviour
    {
        [SerializeField] private Cell[] cells;
        [SerializeField] private Unit checkerPrefab;
        [SerializeField] private TablePalette palette;

        public BoardState Position { get; } = new BoardState();
        public Cell At(int square) => cells[square];

        public void SetLayout(Cell[] boardCells, Unit checker, TablePalette colors)
        {
            cells = boardCells;
            checkerPrefab = checker;
            palette = colors;
        }

        internal void Initialize(BattleController input)
        {
            foreach (Cell cell in cells)
                cell.Initialize(input, palette);

            Position.SetInitialPosition();
            RefreshUnits();
        }

        internal void RefreshUnits()
        {
            foreach (Cell cell in cells)
            {
                if (cell.Unit != null)
                {
                    cell.Unit.TakeOffBoard();
                    cell.Unit.gameObject.SetActive(false);
                    Destroy(cell.Unit.gameObject);
                }

                cell.Unit = Position[cell.Square].HasValue ? Instantiate(checkerPrefab, transform) : null;
                if (cell.Unit != null)
                    cell.Unit.Place(cell, Position[cell.Square].Value, palette);
            }
        }

        internal void Apply(Move move)
        {
            Cell origin = At(move.From);
            Cell destination = At(move.To);
            destination.Unit = origin.Unit;
            origin.Unit = null;
            origin.Hover(false);
            if (move.IsCapture)
            {
                Cell captured = At(move.Captured);
                captured.Unit.TakeOffBoard();
                captured.Unit.gameObject.SetActive(false);
                Destroy(captured.Unit.gameObject);
                captured.Unit = null;
            }

            destination.Unit.Place(destination, Position.Apply(move), palette);
        }

        internal void Highlight(IReadOnlyList<Move> moves, int selected, int pending, bool markCandidates)
        {
            foreach (Cell cell in cells)
                cell.SetMark(CellMark.None);

            foreach (Move move in moves)
            {
                if (selected == move.From)
                    At(move.To).SetMark(CellMark.Destination);
                else if (markCandidates)
                    At(move.From).SetMark(CellMark.Candidate);
            }

            if (selected >= 0)
                At(selected).SetMark(CellMark.Selected);
            if (pending >= 0)
                At(pending).SetMark(CellMark.Pending);
        }
    }
}
