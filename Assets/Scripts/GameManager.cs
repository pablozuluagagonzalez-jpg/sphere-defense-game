using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Won, Lost }

/// <summary>
/// Owns the match: 3-minute timer, win/lose state, kill count and the HUD.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public GameState State { get; private set; } = GameState.Playing;
    public bool IsPlaying => State == GameState.Playing;
    /// <summary>True while the match is frozen (e.g. while the player writes a bug report).</summary>
    public bool IsPaused { get; private set; }
    public float MatchDuration { get; private set; }
    public float TimeRemaining { get; private set; }
    public Arena Arena { get; private set; }
    public int Kills { get; private set; }

    public PlayerController Player { get; set; }
    public Barrier Barrier { get; set; }

    string endReason = "";
    public string EndReason => endReason;
    GUIStyle hudStyle, titleStyle, textStyle;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f; // a restart while paused must not start frozen
    }

    /// <summary>Freezes or resumes the match. Everything driven by Time.deltaTime stops.</summary>
    public void SetPaused(bool paused)
    {
        if (paused && !IsPlaying) return; // nothing to pause on the end screen
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        if (paused) Cursor.lockState = CursorLockMode.None; // give the mouse back to the browser
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Init(float matchDuration, Arena arena)
    {
        MatchDuration = matchDuration;
        TimeRemaining = matchDuration;
        Arena = arena;
    }

    void Update()
    {
        if (IsPlaying)
        {
            TimeRemaining -= Time.deltaTime;
            if (TimeRemaining <= 0f)
            {
                TimeRemaining = 0f;
                State = GameState.Won;
                endReason = "You held the line! The horde retreats.";
                Cursor.lockState = CursorLockMode.None; // free the mouse for the Play Again button
            }
        }
        else if (GameInput.RestartPressed())
        {
            Restart();
        }
    }

    public void AddKill() => Kills++;

    public void Lose(string reason)
    {
        if (!IsPlaying) return;
        State = GameState.Lost;
        endReason = reason;
        Cursor.lockState = CursorLockMode.None; // free the mouse for the Play Again button
    }

    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnGUI()
    {
        // Scale the UI with the window height so it looks the same at any browser size.
        float scale = Screen.height / 720f;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
        float w = Screen.width / scale;

        if (hudStyle == null)
        {
            hudStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            hudStyle.normal.textColor = Color.white;
            titleStyle = new GUIStyle(hudStyle) { fontSize = 56, alignment = TextAnchor.MiddleCenter };
            textStyle = new GUIStyle(hudStyle) { fontSize = 24, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Normal };
        }

        int secs = Mathf.CeilToInt(TimeRemaining);
        string time = $"{secs / 60}:{secs % 60:00}";
        int playerHp = Player != null ? Player.Health : 0;
        int playerMax = Player != null ? Player.MaxHealth : 0;
        int barrierHp = Barrier != null ? Barrier.HealthDisplay : 0;
        int barrierMax = Barrier != null ? Barrier.MaxHealth : 0;

        GUI.Box(new Rect(10, 10, 280, 140), GUIContent.none);
        GUI.Label(new Rect(22, 16, 260, 30), $"Time left: {time}", hudStyle);
        GUI.Label(new Rect(22, 46, 260, 30), $"Player HP: {playerHp} / {playerMax}", hudStyle);
        GUI.Label(new Rect(22, 76, 260, 30), $"Barrier HP: {barrierHp} / {barrierMax}", hudStyle);
        GUI.Label(new Rect(22, 106, 260, 30), $"Kills: {Kills}", hudStyle);

        if (!IsPlaying)
        {
            GUI.Box(new Rect(w / 2 - 320, 220, 640, 280), GUIContent.none);
            GUI.Label(new Rect(w / 2 - 320, 240, 640, 80), State == GameState.Won ? "VICTORY" : "GAME OVER", titleStyle);
            GUI.Label(new Rect(w / 2 - 320, 320, 640, 60), endReason, textStyle);
            if (GUI.Button(new Rect(w / 2 - 110, 400, 220, 60), "Play Again (R)"))
                Restart();
        }
    }
}
