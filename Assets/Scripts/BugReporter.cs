using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// "Report a bug" from inside the game.
///   During a match: press B. The match pauses and the bug tracker opens in a new tab with the
///                   report form already filled in (time left, HP, kills, enemies, platform, build).
///                   Press B again (or click Resume) to continue.
///   End screen:     click "Report a bug".
/// The game only builds a link; you review and send the report from the tracker's page.
/// </summary>
public class BugReporter : MonoBehaviour
{
    string trackerUrl;
    bool reportOpened;
    float guiScale = 1f;
    Rect resumeRect, reportRect; // in scaled GUI coordinates, set in OnGUI, checked in Update
    GUIStyle titleStyle, textStyle, buttonStyle, hintStyle;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void OpenUrlOnNextInput(string url); // Plugins/WebGL/OpenUrl.jslib
#endif

    public void Init(string trackerUrl)
    {
        this.trackerUrl = trackerUrl;
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (GameInput.ReportPressed())
        {
            if (gm.IsPaused) gm.SetPaused(false); // B again resumes
            else Report(gm);
            return;
        }

        // On-screen buttons react on mouse DOWN, so the browser can open the tab on mouse UP.
        if (GameInput.ClickPressed())
        {
            Vector2 p = MouseInGui();
            if (gm.IsPaused && resumeRect.Contains(p)) gm.SetPaused(false);
            else if ((gm.IsPaused || !gm.IsPlaying) && reportRect.Contains(p)) Report(gm);
        }
    }

    void Report(GameManager gm)
    {
        Open(BuildUrl(gm));
        reportOpened = true;
        if (gm.IsPlaying) gm.SetPaused(true);
    }

    string BuildUrl(GameManager gm)
    {
        var query = new List<string> { "report=1" };
        void Add(string key, string value) => query.Add(key + "=" + Uri.EscapeDataString(value));
        string Num(float value) => value.ToString("0.#", CultureInfo.InvariantCulture); // always "151.5", never "151,5"

        Add("platform", PlatformName());
        Add("build_version", Application.version);
        Add("time_left_seconds", Num(gm.TimeRemaining));
        if (gm.Player != null) Add("player_hp", Num(gm.Player.Health));
        if (gm.Barrier != null) Add("barrier_hp", Num(gm.Barrier.HealthDisplay));
        Add("kills", Num(gm.Kills));
        Add("enemies_alive", Num(Mathf.Min(Enemy.Active.Count, 150)));

        string when = gm.State switch
        {
            GameState.Won => "after winning the match",
            GameState.Lost => $"after losing the match ({gm.EndReason})",
            _ => "during a match",
        };
        Add("description", $"Reported from inside the game, {when}.");

        return trackerUrl.TrimEnd('/') + "/?" + string.Join("&", query);
    }

    static string PlatformName()
    {
        if (Application.isEditor) return "editor";
        return Application.platform == RuntimePlatform.WebGLPlayer ? "web" : "windows";
    }

    static void Open(string url)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        OpenUrlOnNextInput(url);
#else
        Application.OpenURL(url);
#endif
    }

    Vector2 MouseInGui()
    {
        Vector2 m = GameInput.PointerPosition();             // pixels, origin bottom-left
        return new Vector2(m.x, Screen.height - m.y) / guiScale; // GUI: origin top-left, scaled
    }

    void OnGUI()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        guiScale = Screen.height / 720f; // same scaling as the HUD in GameManager
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(guiScale, guiScale, 1f));
        float w = Screen.width / guiScale;

        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 56, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            titleStyle.normal.textColor = Color.white;
            textStyle = new GUIStyle(titleStyle) { fontSize = 22, fontStyle = FontStyle.Normal, wordWrap = true };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 20 };
            hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.UpperRight };
            hintStyle.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
        }

        resumeRect = reportRect = Rect.zero;

        if (gm.IsPaused)
        {
            GUI.Box(new Rect(w / 2 - 320, 200, 640, 300), GUIContent.none);
            GUI.Label(new Rect(w / 2 - 320, 215, 640, 70), "PAUSED", titleStyle);
            if (reportOpened)
                GUI.Label(new Rect(w / 2 - 290, 285, 580, 90),
                          "The bug tracker opened in a new browser tab with this match's details filled in.", textStyle);
            resumeRect = new Rect(w / 2 - 230, 400, 220, 60);
            reportRect = new Rect(w / 2 + 10, 400, 220, 60);
            GUI.Box(resumeRect, "Resume (B)", buttonStyle);       // drawn only: clicks are handled in Update
            GUI.Box(reportRect, "Open report again", buttonStyle);
        }
        else if (!gm.IsPlaying)
        {
            reportRect = new Rect(w / 2 - 110, 515, 220, 50);
            GUI.Box(reportRect, "Report a bug", buttonStyle);
        }
        else
        {
            GUI.Label(new Rect(w - 260, 12, 248, 30), "B: report a bug", hintStyle);
        }
    }
}
