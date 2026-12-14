using UnityEngine;
using UnityEngine.EventSystems;

namespace Tactics
{
    public sealed class Cell : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] private Renderer surface;
        [SerializeField] private int square;

        private BattleController controller;
        private TablePalette palette;
        private MaterialPropertyBlock properties;
        private CellMark mark;
        private bool hovered;

        public int Square => square;
        public Unit Unit { get; internal set; }
        public Vector3 UnitPosition => transform.position + Vector3.up * 0.065f;

        public void SetSurface(int index, Renderer cellSurface)
        {
            square = index;
            surface = cellSurface;
        }

        internal void Initialize(BattleController input, TablePalette colors)
        {
            controller = input;
            palette = colors;
            properties = new MaterialPropertyBlock();
            Refresh();
        }

        internal void SetMark(CellMark value)
        {
            if (mark == value)
                return;
            mark = value;
            Refresh();
        }

        internal void Hover(bool value)
        {
            hovered = value;
            Refresh();
        }

        internal void Select() => controller.Select(this);

        public void OnPointerEnter(PointerEventData eventData) => Hover(true);
        public void OnPointerExit(PointerEventData eventData) => Hover(false);

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                Select();
        }

        private void Refresh()
        {
            Material material = mark switch
            {
                CellMark.Candidate => palette.Candidate,
                CellMark.Destination => palette.Destination,
                CellMark.Selected => palette.Selected,
                CellMark.Pending => palette.Pending,
                _ => BoardState.IsDark(square) ? palette.DarkSquare : palette.LightSquare
            };
            surface.sharedMaterial = material;
            properties.SetColor("_Color", hovered ? Color.Lerp(material.color, Color.white, 0.28f) : material.color);
            surface.SetPropertyBlock(properties);
        }
    }
}
