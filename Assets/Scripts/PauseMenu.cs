using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-1000)]
public class PauseMenu : MonoBehaviour
{
    enum Page { Main, Upgrades, HighScores }

    static PauseMenu instance;

    public static bool IsPaused => instance != null && instance.paused;
    // avoid aiming or firing when game is paused
    public static bool BlockGameplayInput => IsPaused ||
        (instance != null && instance.inputBlockedFrame == Time.frameCount);

    Page page;
    int inputBlockedFrame = -1;
    bool paused;
    bool gameOver;
    bool scoreSaved;
    float previousTimeScale;
    bool previousAudioPause;
    CursorLockMode previousCursorLock;
    bool previousCursorVisible;
    GUIStyle titleStyle;
    GUIStyle textStyle;
    GUIStyle rowStyle;
    GUIStyle buttonStyle;

    public static void EnsureExists()
    {
        if (instance != null) return;
        if (UnityEngine.Object.FindAnyObjectByType<PauseMenu>() != null) return;
        new GameObject("Pause Menu").AddComponent<PauseMenu>();
    }
 
    public static void EndGame(){
    EnsureExists();
    instance.ShowGameOver();
}

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this);
            return;
        }
        instance = this;
    }

    void Update()
    {
        if (gameOver) return;//prevents user from resuming once game over has been reached

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (!paused) Pause();
            else if (page != Page.Main) page = Page.Main; // back out of a sub menu first
            else Resume();
        }
    }

    void Pause()
    {
        page = Page.Main;
        StopGame();
    }

    public void Resume()
    {
        if (!paused) return;
        RestoreGameState();
        inputBlockedFrame = Time.frameCount;

        // go straight back to aiming (the editor frees the cursor on Esc)
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    static int CurrentScore =>
        AsteroidManager.Instance != null ? AsteroidManager.Instance.AsteroidsDestroyed : 0;

    void Restart()
    {
        SaveCurrentScoreOnce();
        Resume();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // covers the Quit button, closing the window and leaving play mode
    void OnApplicationQuit()
    {
         SaveCurrentScoreOnce();
    }

    void RestoreGameState()
    {
        if (!paused) return;
        paused = false;
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }

    void OnDestroy()
    {
        if (instance != this) return;
        RestoreGameState();
        instance = null;
    }

    void OnGUI()
    {
        if (!paused) return;
        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 30, alignment = TextAnchor.MiddleCenter };
            titleStyle.normal.textColor = Color.white;
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, alignment = TextAnchor.MiddleCenter };
            textStyle.normal.textColor = Color.white;
            rowStyle = new GUIStyle(textStyle) { alignment = TextAnchor.MiddleLeft };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 20 };
        }

        GUI.depth = -100;
        Matrix4x4 oldMatrix = GUI.matrix;
        Color oldColor = GUI.color;
        Color oldBackground = GUI.backgroundColor;

        //fixed layout, which keeps the menu scaled correctly when window size changes
        float scale = Mathf.Min(Screen.width / 800f, Screen.height / 650f);
        GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width * .5f, Screen.height * .5f, 0f),
            Quaternion.identity, Vector3.one * scale);
        GUI.color = new Color(.01f, .02f, .04f, .92f);
        GUI.DrawTexture(new Rect(-Screen.width / scale, -Screen.height / scale,
            Screen.width * 2f / scale, Screen.height * 2f / scale), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.backgroundColor = new Color(.25f, .4f, .6f);

        // fixed rects, so switching pages mid-frame cannot upset GUILayout
        GUI.Box(new Rect(-260f, -300f, 520f, 600f), GUIContent.none);
        if (gameOver){
        DrawGameOver();
        }
        else
        {
            switch (page)
            {
                case Page.Upgrades: DrawUpgrades(); break;
                case Page.HighScores: DrawHighScores(); break;
                default: DrawMain(); break;
            }
        }

        GUI.matrix = oldMatrix;
        GUI.color = oldColor;
        GUI.backgroundColor = oldBackground;
    }
    
    void DrawGameOver(){
    Text(-230f, "GAME OVER", titleStyle);
    Text(-160f, $"Asteroids destroyed: {CurrentScore}", textStyle);

    if (MenuButton(-70f, "Restart")) Restart();
    if (MenuButton(2f, "Quit")) Quit();

    Text(246f, "The base was destroyed", textStyle);
}

    void DrawMain()
    {
        Text(-282f, "PAUSED", titleStyle);
        Text(-230f, $"Asteroids destroyed this run: {CurrentScore}", textStyle);

        if (MenuButton(-170f, "Resume")) Resume();
        if (MenuButton(-108f, "Upgrades")) page = Page.Upgrades;
        if (MenuButton(-46f, "High Scores")) page = Page.HighScores;
        if (MenuButton(16f, "Restart")) Restart();
        if (MenuButton(78f, "Quit")) Quit();

        Text(246f, "Esc to resume", textStyle);
    }

    void DrawUpgrades()
    {
        Text(-282f, "UPGRADES", titleStyle);

        var upgrades = TurretUpgrades.Instance;
        if (upgrades == null)
        {
            Text(-170f, "No turret to upgrade", textStyle);
        }
        else
        {
            Text(-230f, $"Credits: {upgrades.Credits}", textStyle);

            float y = -180f;
            foreach (var upgrade in upgrades.All)
            {
                GUI.Label(new Rect(-220f, y, 270f, 28f),
                    $"{upgrade.Name}  (Lv {upgrade.Level}/{upgrade.MaxLevel})", rowStyle);
                string value = upgrade.Maxed ? $"{upgrade.Value}" : $"{upgrade.Value}  >  {upgrade.NextValue}";
                GUI.Label(new Rect(-220f, y + 30f, 270f, 28f), value, rowStyle);

                GUI.enabled = upgrades.CanBuy(upgrade);
                string label = upgrade.Maxed ? "MAX" : $"Buy ({upgrade.Cost})";
                if (GUI.Button(new Rect(70f, y + 4f, 150f, 50f), label, buttonStyle))
                    upgrades.TryBuy(upgrade);
                GUI.enabled = true;

                y += 90f;
            }
        }

        if (MenuButton(160f, "Back")) page = Page.Main;
        Text(246f, "Destroy asteroids to earn credits", textStyle);
    }

    void DrawHighScores()
    {
        Text(-282f, "HIGH SCORES", titleStyle);
        Text(-230f, "Asteroids destroyed", textStyle);

        var scores = HighScores.Load();
        if (scores.Count == 0) Text(-170f, "No finished runs yet", textStyle);
        for (int i = 0; i < scores.Count; i++)
            Text(-170f + i * 40f, $"{i + 1}.   {scores[i]}", textStyle);

        if (MenuButton(160f, "Back")) page = Page.Main;
    }

    // a line of centred text across the panel
    static void Text(float y, string text, GUIStyle style)
    {
        GUI.Label(new Rect(-250f, y, 500f, 44f), text, style);
    }

    bool MenuButton(float y, string label)
    {
        return GUI.Button(new Rect(-180f, y, 360f, 52f), label, buttonStyle);
    }

    void ShowGameOver()
{
    if (gameOver) return;

    gameOver = true;
    page = Page.Main;
    StopGame();
    SaveCurrentScoreOnce();
}

void StopGame()
{
    previousTimeScale = Time.timeScale;
    previousAudioPause = AudioListener.pause;
    previousCursorLock = Cursor.lockState;
    previousCursorVisible = Cursor.visible;

    paused = true;
    inputBlockedFrame = Time.frameCount;
    Time.timeScale = 0f;
    AudioListener.pause = true;
    Cursor.lockState = CursorLockMode.None;
    Cursor.visible = true;
}

void SaveCurrentScoreOnce()
{
    if (scoreSaved) return;

    HighScores.Add(CurrentScore);
    scoreSaved = true;
}
}
