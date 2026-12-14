using IngameDebugConsole;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Tactics
{
    [DefaultExecutionOrder(-50)]
    public sealed class BattleController : MonoBehaviour
    {
        private const float RestartDuration = 0.9f;

        [SerializeField] private Battlefield field;
        [SerializeField] private PlayerController player;
        [SerializeField] private BoardHud hud;
        [SerializeField] private InputActionAsset actions;

        private InputAction cancel;
        private InputAction confirm;
        private InputAction restart;
        private float restartTime;
        private bool waitForRestartKeyRelease;

        internal CheckersCommand Command { get; private set; }
        internal Battlefield Field => field;
        internal float RestartProgress => restartTime / RestartDuration;

        public void SetDependencies(Battlefield board, PlayerController moves, BoardHud view, InputActionAsset input)
        {
            field = board;
            player = moves;
            hud = view;
            actions = input;
        }

        private void Awake()
        {
            field.Initialize(this);
            Command = new CheckersCommand(field, player, hud);
            cancel = actions.FindAction("Board/Cancel", true);
            confirm = actions.FindAction("Board/Confirm", true);
            restart = actions.FindAction("Board/Restart", true);
        }

        private void OnEnable()
        {
            cancel.performed += OnCancel;
            confirm.performed += OnConfirm;
            cancel.Enable();
            confirm.Enable();
            restart.Enable();
            waitForRestartKeyRelease = Keyboard.current?.tabKey.isPressed == true;
        }

        private void OnDisable()
        {
            cancel.performed -= OnCancel;
            confirm.performed -= OnConfirm;
            cancel.Disable();
            confirm.Disable();
            restart.Disable();
        }

        private void Start() => Debug.Log("Доска готова. Светлые ходят первыми.");

        private void Update()
        {
            if (waitForRestartKeyRelease && Keyboard.current?.tabKey.isPressed != true)
                waitForRestartKeyRelease = false;
            bool holding = restart.IsPressed() && !waitForRestartKeyRelease && !ConsoleOpen;
            if (holding)
            {
                restartTime += Time.unscaledDeltaTime;
                hud.ShowRestart(RestartProgress);
                if (restartTime >= RestartDuration)
                {
                    enabled = false;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                }
            }
            else if (restartTime > 0f)
            {
                restartTime = 0f;
                hud.ShowRestart(0f);
            }
        }

        internal void Select(Cell cell)
        {
            if (!ConsoleOpen)
                Command.Interact(cell);
        }

        private static bool ConsoleOpen => DebugLogManager.Instance != null && DebugLogManager.Instance.IsLogWindowVisible;

        private void OnCancel(InputAction.CallbackContext context)
        {
            if (!ConsoleOpen)
                Command.Cancel();
        }

        private void OnConfirm(InputAction.CallbackContext context)
        {
            if (!ConsoleOpen)
                Command.Confirm();
        }
    }
}
