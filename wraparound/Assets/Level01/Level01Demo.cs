using UnityEngine;

// Standalone review HUD only. Not installed in the integration Level01 scene.
public sealed class Level01Demo : MonoBehaviour
{
    public LevelFlow level;
    public PlayerController2D player;
    private bool paused;
    private GUIStyle title, text, small, button;
    private readonly Color ink = new Color(.83f, .91f, .94f);

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && !level.IsComplete)
        {
            paused = !paused;
            Time.timeScale = paused ? 0f : 1f;
        }
        if (Input.GetKeyDown(KeyCode.R) && level.IsComplete) Restart();
        if (level.IsComplete && player.enabled)
        {
            player.GetComponent<Rigidbody2D>().velocity = Vector2.zero;
            player.GetComponent<Rigidbody2D>().simulated = false;
            player.enabled = false;
        }
    }

    private void Restart()
    {
        paused = false;
        Time.timeScale = 1f;
        player.enabled = true;
        player.GetComponent<Rigidbody2D>().simulated = true;
        level.RestartLevel();
    }

    private void OnDestroy() { Time.timeScale = 1f; }

    private void Styles()
    {
        if (title != null) return;
        title = new GUIStyle(GUI.skin.label) { fontSize = 29, fontStyle = FontStyle.Bold };
        title.normal.textColor = ink;
        text = new GUIStyle(GUI.skin.label) { fontSize = 19, alignment = TextAnchor.MiddleCenter };
        text.normal.textColor = ink;
        small = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        small.normal.textColor = new Color(.52f, .68f, .74f);
        button = new GUIStyle(GUI.skin.button) { fontSize = 18, fixedHeight = 43 };
    }

    private void OnGUI()
    {
        Styles();
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
            new Vector3(Screen.width / 1280f, Screen.height / 720f, 1));
        GUI.color = new Color(.025f, .055f, .085f, .96f);
        GUI.DrawTexture(new Rect(0, 0, 1280, 82), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0, 672, 1280, 48), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(35, 13, 550, 40), "01  /  CALIBRATION ROOM", title);
        GUI.Label(new Rect(38, 52, 600, 22), "SCREEN-WRAP RESEARCH STATION   /   LEVEL 1 DEMO", small);
        var keyLabel = level.IsComplete ? "LEVEL 1 COMPLETE" :
            level.HasKey ? "KEY ACQUIRED  /  REACH THE EXIT" : "FIND THE GOLD KEY";
        GUI.color = level.HasKey ? new Color(1f, .78f, .29f) : ink;
        GUI.Label(new Rect(840, 24, 405, 35), keyLabel, text);
        GUI.color = Color.white;
        GUI.Label(new Rect(35, 686, 850, 25), "A / D  or  arrows   MOVE       SPACE / W   JUMP       R   RETRY       ESC   PAUSE", small);
        GUI.Label(new Rect(1000, 686, 250, 25), "UNITY 2022.3.62f1", small);

        if (!paused && !level.IsComplete)
        {
            string hint = level.HasKey ? "Climb the staggered steps, wait for the teal scanner, and reach the upper exit."
                : "Jump the electrified grate and wrap left to collect the key.";
            GUI.Label(new Rect(165, 92, 950, 34), hint, text);
        }
        if (!paused && !level.IsComplete) return;
        GUI.color = new Color(0f, .02f, .04f, .78f);
        GUI.DrawTexture(new Rect(0, 82, 1280, 590), Texture2D.whiteTexture);
        GUI.color = Color.white;
        var heading = level.IsComplete ? "OBSERVATION COMPLETE" : "PAUSED";
        var headingStyle = new GUIStyle(title) { alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(280, 230, 720, 60), heading, headingStyle);
        GUI.Label(new Rect(230, 300, 820, 45), level.IsComplete ?
            "Key collected. High return route completed. Ready for the Level 2 handoff." :
            "Take your time. The room will wait.", text);
        if (paused && GUI.Button(new Rect(480, 365, 320, 43), "CONTINUE", button))
        { paused = false; Time.timeScale = 1f; }
        if (GUI.Button(new Rect(480, paused ? 420 : 365, 320, 43), "RETRY LEVEL 1", button)) Restart();
        if (GUI.Button(new Rect(480, paused ? 475 : 420, 320, 43), "QUIT DEMO", button)) Application.Quit();
    }
}
