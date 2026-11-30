using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds a minimal playable scene (ground, base, turret) at Play time
/// ONLY when the open scene has no TurretController. It never touches the saved
/// scene file, so it can't cause merge conflicts with Kyle's environment work.
/// Once the real scene has a turret, this does nothing.
/// </summary>
public static class SceneScaffold
{
    static readonly Color Gray = new Color(0.45f, 0.48f, 0.52f);
    static readonly Color DarkGray = new Color(0.2f, 0.22f, 0.25f);
    static readonly Color Blue = new Color(0.15f, 0.35f, 0.65f);
    static readonly Color Orange = new Color(0.95f, 0.5f, 0.1f);
    static readonly Color Cyan = new Color(0.2f, 0.9f, 1f);

    //runs after scene load to fully initilize scene
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Initialize()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Build();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Build();
    }

    static void Build()
    {
        PauseMenu.EnsureExists();
        if (Object.FindAnyObjectByType<TurretController>() != null) return;

        Make(PrimitiveType.Plane, "Ground", new Vector3(0, 0, 0), new Vector3(8, 1, 8), new Color(0.15f, 0.17f, 0.2f));
        var baseObject = Make(PrimitiveType.Cube, "Base (placeholder)", new Vector3(0, 0.5f, 0), new Vector3(6, 1, 6), new Color(0.25f, 0.3f, 0.42f));
        baseObject.AddComponent<BaseHealth>();

        var turret = new GameObject("Turret");
        turret.transform.position = new Vector3(0, 1f, 0);
        // turret mount
        AddPart(turret.transform, PrimitiveType.Cylinder, "Turret Base", new Vector3(0, 0.15f, 0), new Vector3(3, 0.15f, 3), DarkGray);
        AddPart(turret.transform, PrimitiveType.Cylinder, "Trim Ring", new Vector3(0, 0.33f, 0), new Vector3(2.4f, 0.04f, 2.4f), Orange);
        AddPart(turret.transform, PrimitiveType.Cylinder, "Pedestal", new Vector3(0, 0.6f, 0), new Vector3(1.2f, 0.35f, 1.2f), Blue);
        AddPart(turret.transform, PrimitiveType.Cube, "Left Arm", new Vector3(-1.1f, 0.75f, 0), new Vector3(0.2f, 0.9f, 0.4f), Blue);
        AddPart(turret.transform, PrimitiveType.Cube, "Right Arm", new Vector3(1.1f, 0.75f, 0), new Vector3(0.2f, 0.9f, 0.4f), Blue);

        var head = new GameObject("Head");
        head.transform.SetParent(turret.transform, false);
        head.transform.localPosition = new Vector3(0, 1.5f, 0);

        // twin cannons, one on each side of the camera
        foreach (float x in new[] { -0.75f, 0.75f })
        {
            AddPart(head.transform, PrimitiveType.Cube, "Gun Body", new Vector3(x, -0.45f, 0.4f), new Vector3(0.35f, 0.35f, 1f), Blue);
            AddPart(head.transform, PrimitiveType.Cube, "Gun Stripe", new Vector3(x, -0.26f, 0.5f), new Vector3(0.37f, 0.04f, 0.2f), Orange);
            var barrel = AddPart(head.transform, PrimitiveType.Cylinder, "Barrel", new Vector3(x, -0.45f, 1.5f), new Vector3(0.14f, 0.6f, 0.14f), DarkGray);
            barrel.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var muzzle = AddPart(head.transform, PrimitiveType.Cylinder, "Muzzle", new Vector3(x, -0.45f, 2.15f), new Vector3(0.2f, 0.06f, 0.2f), Cyan);
            muzzle.transform.localRotation = Quaternion.Euler(90, 0, 0);
        }

        var cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
        }
        cam.transform.SetParent(head.transform, false);
        cam.transform.localPosition = Vector3.zero;
        cam.transform.localRotation = Quaternion.identity;

        var controller = turret.AddComponent<TurretController>();
        controller.head = head.transform;
        controller.aimCamera = cam;
    }

    // a visual-only primitive attached to the turret
    static GameObject AddPart(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color)
    {
        var part = Make(type, name, Vector3.zero, scale, color);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = pos;
        var collider = part.GetComponent<Collider>();
        collider.enabled = false; // turret parts should not block shots
        Object.Destroy(collider);
        return part;
    }

    static GameObject Make(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>();
        if (r != null) r.material.color = color;
        return go;
    }
}
