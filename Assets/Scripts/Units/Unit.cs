using UnityEngine;
using UnityEngine.EventSystems;

namespace Tactics
{
    public sealed class Unit : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] private Renderer body;
        [SerializeField] private GameObject crown;

        public Cell Cell { get; private set; }
        public Piece Data { get; private set; }

        public void SetModel(Renderer chipBody, GameObject kingCrown)
        {
            body = chipBody;
            crown = kingCrown;
        }

        internal void Place(Cell cell, Piece piece, TablePalette palette)
        {
            Cell = cell;
            Data = piece;
            body.sharedMaterial = piece.Side == Side.Ivory ? palette.Ivory : palette.Charcoal;
            crown.SetActive(piece.Kind == PieceKind.King);
            transform.position = cell.UnitPosition;
        }

        internal void TakeOffBoard()
        {
            Cell?.Hover(false);
            Cell = null;
        }

        public void OnPointerEnter(PointerEventData eventData) => Cell?.Hover(true);
        public void OnPointerExit(PointerEventData eventData) => Cell?.Hover(false);

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                Cell?.Select();
        }
    }
}
