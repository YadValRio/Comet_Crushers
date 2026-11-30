using UnityEngine;

/// <summary>
/// Tints the screen red for a moment when the base takes a hit, then fades out.
/// </summary>
public class DamageFlash : MonoBehaviour
{
    [SerializeField] private Color color = new Color(0.9f, 0.05f, 0.05f);
    [SerializeField, Range(0f, 1f)] private float strength = 0.3f; // opacity at the moment of the hit
    [SerializeField] private float duration = 0.4f;                // seconds to fade out

    float timeLeft;

    public void Play()
    {
        timeLeft = duration;
    }

    void Update()
    {
        // scaled time, so the fade holds while the game is paused
        if (timeLeft > 0f) timeLeft -= Time.deltaTime;
    }

    void OnGUI()
    {
        if (timeLeft <= 0f || PauseMenu.IsPaused) return;

        GUI.depth = 10; // behind the crosshair and score text
        Color oldColor = GUI.color;
        GUI.color = new Color(color.r, color.g, color.b, strength * (timeLeft / duration));
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = oldColor;
    }
}
