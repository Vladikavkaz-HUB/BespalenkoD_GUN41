using UnityEngine;
using UnityEngine.UI;

namespace Tactics
{
    public sealed class BoardHud : MonoBehaviour
    {
        [SerializeField] private Text sideLabel;
        [SerializeField] private Text turnLabel;
        [SerializeField] private Text prompt;
        [SerializeField] private Image sideMarker;
        [SerializeField] private GameObject restartPanel;
        [SerializeField] private Image restartFill;

        public void SetElements(Text side, Text turn, Text instruction, Image marker, GameObject panel, Image fill)
        {
            sideLabel = side;
            turnLabel = turn;
            prompt = instruction;
            sideMarker = marker;
            restartPanel = panel;
            restartFill = fill;
        }

        internal void ShowTurn(Side side, int turn, GameStatus status, bool hasMoves, bool captureRequired, bool chain)
        {
            bool ivory = side == Side.Ivory;
            sideMarker.color = ivory ? new Color32(238, 219, 167, 255) : new Color32(123, 150, 178, 255);
            sideLabel.text = ivory ? "Ход светлых" : "Ход тёмных";
            turnLabel.text = $"ХОД {turn:00}";
            prompt.text = !hasMoves ? "Доступных ходов нет. Удерживайте Tab, чтобы начать заново."
                : status == GameStatus.Animating ? "Шашка перемещается…"
                : status == GameStatus.Confirm ? "Нажмите пробел, чтобы подтвердить ход."
                : chain ? "Продолжите взятие этой же шашкой."
                : status == GameStatus.Destination ? "Выберите подсвеченную клетку."
                : captureRequired ? "Взятие обязательно. Выберите подсвеченную шашку."
                : "Выберите свою шашку.";
        }

        internal void ShowRestart(float progress)
        {
            bool active = progress > 0f;
            if (restartPanel.activeSelf != active)
                restartPanel.SetActive(active);
            restartFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
        }
    }
}
