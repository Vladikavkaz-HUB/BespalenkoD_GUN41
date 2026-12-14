using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class ArenaRound : MonoBehaviour
{
    [SerializeField, Min(1)] private int _requiredKills = 2;
    [SerializeField] private string _menuScene = "SampleScene";

    public bool ArenaCleared { get; private set; }

    private string _result;
    private AsyncOperation _loading;

    private void OnDisable() => Time.timeScale = 1f;

    public void ObserveHealth(int health)
    {
        if (health == 0)
            EndRound("Defeat");
    }

    public void ObserveKills(int kills)
    {
        if (kills >= _requiredKills)
            ArenaCleared = true;
    }

    public void CompleteExtraction()
    {
        if (ArenaCleared)
            EndRound("Victory");
    }

    private void EndRound(string result)
    {
        if (_result != null)
            return;

        _result = result;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnGUI()
    {
        if (_result == null)
            return;

        float width = Mathf.Min(Screen.width, 320f);
        GUILayout.BeginArea(new Rect((Screen.width - width) / 2f, Screen.height / 2f - 85f,
            width, 170f), GUI.skin.box);
        GUILayout.Label(_result);
        if (_loading != null)
            GUILayout.Label($"Loading {Mathf.Min(100f, _loading.progress / 0.9f * 100f):0}%");
        else
        {
            if (GUILayout.Button("Restart"))
                _loading = SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
            else if (GUILayout.Button("Main menu"))
                _loading = SceneManager.LoadSceneAsync(_menuScene);
        }
        GUILayout.EndArea();
    }
}
