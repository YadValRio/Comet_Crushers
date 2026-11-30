using UnityEngine;

/// <summary>
/// Puts a "!" on the edge of the screen for every asteroid that is out of view,
/// on the side the player should turn toward.
/// </summary>
[RequireComponent(typeof(AsteroidManager))]
public class OffscreenWarnings : MonoBehaviour
{
    const float Size = 34f;
    const float EdgeMargin = 16f;

    AsteroidManager asteroids;
    GUIStyle style;

    void Awake()
    {
        asteroids = GetComponent<AsteroidManager>();
    }

    void OnGUI()
    {
        Camera cam = Camera.main;
        if (cam == null || PauseMenu.IsPaused) return;

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label)
                { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = Color.white;
        }

        foreach (var asteroid in asteroids.ActiveAsteroids)
        {
            if (asteroid == null) continue;

            Vector3 position = asteroid.transform.position;
            Vector3 view = cam.WorldToViewportPoint(position);
            bool visible = view.z > 0f && view.x >= 0f && view.x <= 1f && view.y >= 0f && view.y <= 1f;
            if (!visible) DrawWarning(cam.transform.InverseTransformPoint(position));
        }
    }

    // local is the asteroid's position as seen from the camera
    void DrawWarning(Vector3 local)
    {
        // screen y runs downward
        var direction = new Vector2(local.x, -local.y);
        // straight behind has no side, so point to the bottom edge
        if (direction.sqrMagnitude < 0.0001f) direction = Vector2.up;

        var center = new Vector2(Screen.width, Screen.height) * 0.5f;
        Vector2 reach = center - Vector2.one * (EdgeMargin + Size * 0.5f);

        // stretch the direction until it touches the nearest screen edge
        float scale = Mathf.Min(
            reach.x / Mathf.Max(Mathf.Abs(direction.x), 0.0001f),
            reach.y / Mathf.Max(Mathf.Abs(direction.y), 0.0001f));
        Vector2 point = center + direction * scale;

        var box = new Rect(point.x - Size * 0.5f, point.y - Size * 0.5f, Size, Size);
        Color oldColor = GUI.color;
        GUI.color = new Color(0.9f, 0.3f, 0.05f, 0.9f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(box, "!", style);
        GUI.color = oldColor;
    }
}
