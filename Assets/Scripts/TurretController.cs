using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Player turret: mouse aims (yaw on this object, pitch on <see cref="head"/>),
/// left mouse or space fires. The camera is a child of <see cref="head"/> so the player
/// sees from the turret's perspective. Esc opens the pause menu.
/// </summary>
public class TurretController : MonoBehaviour
{
    [Header("References")]
    public Transform head;          // pitches up/down; camera is its child
    public Camera aimCamera;

    [Header("Aiming")]
    public float sensitivity = 0.12f;       // degrees per mouse pixel
    public float minPitch = -60f;
    public float maxPitch = 80f;
    public float yawLimit = 180f;           // total +/- from start heading (180 = free spin)

    [Header("Firing")]
    public float fireRate = 2f;             // shots per second
    public float projectileSpeed = 35f;
    public float projectileDamage = 1f;     // per volley, split between the two guns
    public Vector3 muzzleOffset = new Vector3(0.75f, -0.45f, 2.3f); // right muzzle, relative to head
    public float aimDistance = 30f;         // where the shots meet when nothing is under the crosshair

    float yaw, pitch, nextFireTime, startYaw;

    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip shootingSound;

    const string ShootingSoundResourcePath = "Audio/Gun_Sound";

    void Awake() // Ensure we have an AudioSource and load the shooting sound
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.spatialBlend = 0f;
            }
        }

        audioSource.playOnAwake = false;

        if (shootingSound == null)
        {
            shootingSound = Resources.Load<AudioClip>(ShootingSoundResourcePath);
            if (shootingSound == null)
            {
                Debug.LogError(
                    $"Shooting sound not found at Assets/Resources/{ShootingSoundResourcePath}.",
                    this);
            }
        }
    }

    void Start()
    {
        // added here so any turret, scene or scaffold built, can be upgraded
        if (!TryGetComponent<TurretUpgrades>(out _)) gameObject.AddComponent<TurretUpgrades>();

        startYaw = yaw = transform.eulerAngles.y;
        if (!PauseMenu.IsPaused) LockCursor(true);
    }

    void Update()
    {
        if (PauseMenu.BlockGameplayInput) return;

        var mouse = Mouse.current;
        if (mouse == null) return;

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (mouse.leftButton.wasPressedThisFrame) LockCursor(true);
            return;
        }

        Aim(mouse.delta.ReadValue());

        bool spaceHeld = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
        if ((mouse.leftButton.isPressed || spaceHeld) && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + 1f / fireRate;
            Fire();
        }
    }

    void Aim(Vector2 delta)
    {
        yaw += delta.x * sensitivity;
        pitch = Mathf.Clamp(pitch - delta.y * sensitivity, minPitch, maxPitch);
        if (yawLimit < 180f) // 180 or more means no limit
            yaw = Mathf.Clamp(yaw, startYaw - yawLimit, startYaw + yawLimit);
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (head != null) head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    void Fire()
    {
        if (shootingSound != null)
        {
            audioSource.PlayOneShot(shootingSound, 0.25f); // Play the shooting sound at a lower volume
        }

        Transform aim = aimCamera != null ? aimCamera.transform : head;
        Vector3 target = AimPoint(aim);

        // one shot from each muzzle, both heading for the crosshair
        SpawnProjectile(new Vector3(-muzzleOffset.x, muzzleOffset.y, muzzleOffset.z), target);
        SpawnProjectile(muzzleOffset, target);
    }

    // the asteroid under the crosshair, or a point straight ahead
    Vector3 AimPoint(Transform aim)
    {
        float distance = float.MaxValue;
        foreach (var hit in Physics.RaycastAll(aim.position, aim.forward, 200f))
        {
            if (hit.distance < distance && hit.collider.GetComponentInParent<IDamageable>() != null)
                distance = hit.distance;
        }
        if (distance == float.MaxValue) distance = aimDistance;
        return aim.position + aim.forward * distance;
    }

    void SpawnProjectile(Vector3 offset, Vector3 target)
    {
        Vector3 spawn = head.TransformPoint(offset);

        var shot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shot.name = "Projectile";
        shot.transform.SetPositionAndRotation(spawn, Quaternion.LookRotation(target - spawn));
        shot.transform.localScale = Vector3.one * 0.25f;
        var r = shot.GetComponent<Renderer>();
        if (r != null) r.material.color = new Color(1f, 0.85f, 0.2f);

        shot.AddComponent<Rigidbody>();
        var p = shot.AddComponent<Projectile>();
        p.speed = projectileSpeed;
        p.damage = projectileDamage * 0.5f;
    }

    static void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void OnGUI()
    {
        if (PauseMenu.IsPaused) return;

        // Simple crosshair
        float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(cx - 8f, cy - 1f, 16f, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx - 1f, cy - 8f, 2f, 16f), Texture2D.whiteTexture);
        if (Cursor.lockState != CursorLockMode.Locked)
            GUI.Label(new Rect(cx - 90f, cy + 20f, 220f, 24f), "Click to aim (Esc pauses)");
    }
}
