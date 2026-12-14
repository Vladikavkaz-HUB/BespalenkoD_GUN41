using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class ArenaMenu : MonoBehaviour
{
    [SerializeField] private string _gameScene = "GameScene";
    private AsyncOperation _loading;

    private void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnGUI()
    {
        float width = Mathf.Min(Screen.width, 320f);
        GUILayout.BeginArea(new Rect((Screen.width - width) / 2f, Screen.height / 2f - 85f,
            width, 170f), GUI.skin.box);
        GUILayout.Label("TPS Shooter");
        GUILayout.Label("Defeat both enemies, find the keycard and extract. WASD to move, LMB to fire, RMB to aim, R to reload, 1–5 to equip, V for melee.");
        if (_loading != null)
            GUILayout.Label($"Loading {Mathf.Min(100f, _loading.progress / 0.9f * 100f):0}%");
        else
        {
            if (GUILayout.Button("Play"))
                _loading = SceneManager.LoadSceneAsync(_gameScene);
            if (GUILayout.Button("Quit"))
                Application.Quit();
        }
        GUILayout.EndArea();
    }
}
