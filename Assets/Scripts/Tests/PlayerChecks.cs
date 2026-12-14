using System;
using System.Collections;
using IngameDebugConsole;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Tactics
{
    internal sealed class PlayerChecks : MonoBehaviour
    {
        private Keyboard keyboard;
        private Mouse mouse;
        private string runtimeError;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartWhenRequested()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-tactics-checks") < 0)
                return;
            var runner = new GameObject("Local build checks").AddComponent<PlayerChecks>();
            DontDestroyOnLoad(runner.gameObject);
            runner.StartCoroutine(runner.Run());
        }

        private IEnumerator Run()
        {
            Application.logMessageReceived += ReadLog;
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            IEnumerator checks = Play();
            while (true)
            {
                object step;
                try
                {
                    if (!checks.MoveNext())
                    {
                        Require(runtimeError == null, runtimeError);
                        Debug.Log("CHECKERS_CHECKS_OK");
                        Application.Quit(0);
                        yield break;
                    }
                    step = checks.Current;
                }
                catch (Exception exception)
                {
                    Debug.LogError("CHECKERS_CHECKS_FAILED " + exception);
                    Application.Quit(1);
                    yield break;
                }
                yield return step;
            }
        }

        private IEnumerator Play()
        {
            yield return null;
            yield return null;
            var battle = FindObjectOfType<BattleController>();
            Require(battle != null, "Controller is present");
            Battlefield field = battle.Field;
            CheckersCommand command = battle.Command;
            Require(CountPieces(field, Side.Ivory) == 12 && CountPieces(field, Side.Charcoal) == 12,
                "24 initial checkers");
            Require(command.CurrentSide == Side.Ivory, "Ivory begins");
            var sidebar = GameObject.Find("Sidebar").transform;
            Text title = sidebar.Find("Title").GetComponent<Text>();
            string controls = sidebar.Find("Control list").GetComponent<Text>().text;
            string instructions = "ЛКМ — выбрать шашку и клетку\nПробел — подтвердить ход\nEsc — отменить выбор";
            Require(title.text == "ШАШКИ" && title.font.HasCharacter('Ш') && title.font.HasCharacter('ё')
                && controls.StartsWith(instructions, StringComparison.Ordinal), "Russian title, Cyrillic font and control hints");
            Debug.Log("PASS Russian title, Cyrillic font and control hints");

            Cell origin = At(field, 0, 2);
            Cell destination = At(field, 1, 3);
            Text prompt = sidebar.Find("Turn panel/Instruction").GetComponent<Text>();
            yield return Click(At(field, 1, 5));
            Require(command.SelectedSquare == -1, "Cannot select opponent");
            yield return Click(origin);
            Require(command.Status == GameStatus.Destination && command.SelectedSquare == origin.Square, "Select a checker");
            Require(HasMark(origin, "Selected") && HasMark(destination, "Destination"),
                "The selected checker and its destination are highlighted");
            yield return Click(destination);
            Require(command.Status == GameStatus.Confirm, "Select destination");
            Require(prompt.text == "Нажмите пробел, чтобы подтвердить ход.", "Russian confirmation prompt");
            yield return Tap(Key.Escape);
            Require(command.Status == GameStatus.Destination && origin.Unit != null, "Esc cancels pending move");
            yield return Click(destination);
            yield return Tap(Key.Space);
            yield return new WaitForSecondsRealtime(0.35f);
            Require(command.CurrentSide == Side.Charcoal && origin.Unit == null && destination.Unit != null,
                "Space completes the move and changes the turn");
            Debug.Log("PASS Scene, mouse selection, cancel, confirm and alternating turns");

            field.Position.SetPosition(
                (BoardState.Square(7, 7), new Piece(Side.Charcoal)),
                (BoardState.Square(1, 1), new Piece(Side.Charcoal)),
                (BoardState.Square(6, 6), new Piece(Side.Ivory)),
                (BoardState.Square(4, 4), new Piece(Side.Ivory)));
            field.RefreshUnits();
            command.RefreshTurn();
            yield return new WaitForFixedUpdate();

            Cell attacker = At(field, 7, 7);
            Require(HasMark(attacker, "Required Capture"), "Required capture's checker is marked");
            yield return Click(At(field, 1, 1));
            Require(command.SelectedSquare == -1, "Mandatory capture blocks another checker");
            yield return Click(attacker);
            yield return Click(At(field, 5, 5));
            yield return Tap(Key.Space);
            yield return new WaitForSecondsRealtime(0.35f);
            yield return Tap(Key.Escape);
            Require(command.CurrentSide == Side.Charcoal && command.SelectedSquare == BoardState.Square(5, 5),
                "Capture chain cannot be cancelled");
            Require(HasMark(At(field, 3, 3), "Destination"), "The next capture's square is marked");
            yield return Click(At(field, 3, 3));
            yield return Tap(Key.Space);
            yield return new WaitForSecondsRealtime(0.35f);
            Require(CountPieces(field, Side.Ivory) == 0 && command.CurrentSide == Side.Ivory,
                "The second capture removes the checker and ends the turn");
            Debug.Log("PASS Mandatory capture, continued capture and locked turn");

            field.Position.SetPosition(
                (BoardState.Square(1, 5), new Piece(Side.Ivory)),
                (BoardState.Square(2, 6), new Piece(Side.Charcoal)));
            field.RefreshUnits();
            command.RefreshTurn();
            yield return new WaitForFixedUpdate();
            yield return Click(At(field, 1, 5));
            Cell promotion = At(field, 3, 7);
            yield return Click(promotion);
            yield return Tap(Key.Space);
            yield return new WaitForSecondsRealtime(0.35f);
            Require(promotion.Unit != null && promotion.Unit.Data.Kind == PieceKind.King
                && promotion.Unit.transform.Find("King crown").gameObject.activeSelf, "Promotion reveals the crown");
            Debug.Log("PASS Promotion and distinct king model");

            var console = DebugLogManager.Instance;
            Require(console != null, "In-game debug console prefab");
            console.ShowLogWindow();
            yield return null;
            Require(console.IsLogWindowVisible, "In-game log window opens");
            Require(console.GetAllLogs().Contains("Доска готова."), "Localized startup log is visible in the console");
            console.HideLogWindow();
            Debug.Log("PASS In-game debug console");

            int scene = SceneManager.GetActiveScene().handle;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab));
            yield return new WaitForSecondsRealtime(0.35f);
            Require(battle.RestartProgress > 0 && battle.RestartProgress < 1, "Restart shows progress");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
            Require(SceneManager.GetActiveScene().handle == scene && battle.RestartProgress == 0f, "Early release cancels restart");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab));
            yield return new WaitForSecondsRealtime(1.2f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Require(SceneManager.GetActiveScene().handle != scene, "Holding Tab reloads the scene");
            var restarted = FindObjectOfType<BattleController>();
            Require(restarted.Command.CurrentSide == Side.Ivory && CountPieces(restarted.Field, Side.Charcoal) == 12,
                "Restart restores initial board and turn");
            Debug.Log("PASS Restart progress, cancellation and scene reload");
        }

        private IEnumerator Click(Cell cell)
        {
            Vector3 world = cell.UnitPosition + Vector3.up * (cell.Unit != null ? 0.1f : 0f);
            Vector2 point = Camera.main.WorldToScreenPoint(world);
            var state = new MouseState { position = point };
            InputSystem.QueueStateEvent(mouse, state);
            yield return null;
            InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left, false));
            yield return null;
            yield return null;
        }

        private IEnumerator Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private static Cell At(Battlefield field, int x, int z) => field.At(BoardState.Square(x, z));

        private static bool HasMark(Cell cell, string materialName) =>
            cell.GetComponent<Renderer>().sharedMaterial.name == materialName;

        private static int CountPieces(Battlefield field, Side side)
        {
            int total = 0;
            for (int square = 0; square < BoardState.Count; square++)
                if (field.Position[square] is Piece piece && piece.Side == side)
                    total++;
            return total;
        }

        private void ReadLog(string message, string stack, LogType type)
        {
            if (runtimeError == null && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
                runtimeError = message;
        }

        private void OnDestroy() => Application.logMessageReceived -= ReadLog;

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
