using UnityEngine;

/// <summary>
/// The blue sphere. The mouse turns it (over-the-shoulder style), WASD moves it relative
/// to where it faces, and it carries a machine gun:
///   click once  = single shot
///   hold        = automatic fire
///   recoil      = bullet spread and camera kick grow with every consecutive shot
///   overheat    = after 15 consecutive shots the gun needs a short cooldown
/// It cannot leave the arena or step inside the barrier ring.
/// </summary>
public class PlayerController : MonoBehaviour
{
    [System.Serializable]
    public struct GunSettings
    {
        public float fireRate;          // shots per second while held
        public int burstLimit;          // consecutive shots before overheating
        public float overheatCooldown;  // seconds the gun is locked after a full burst
        public float burstResetTime;    // a pause this long resets the consecutive-shot count
        public float baseSpread;        // degrees of random spread on the first shot
        public float spreadPerShot;     // extra spread added by each consecutive shot
        public float maxSpread;         // spread never exceeds this
        public float recoilKick;        // camera kick (degrees) per shot, grows with the burst
        public float recoilRecovery;    // how fast the camera settles back
    }

    public int MaxHealth { get; private set; }
    public int Health { get; private set; }
    public float Radius { get; private set; }

    /// <summary>Turn angle in degrees (0 = facing north, toward the enemies).</summary>
    public float Yaw { get; private set; }
    /// <summary>Camera tilt in degrees (positive = looking down at the stage).</summary>
    public float Pitch { get; private set; }
    /// <summary>Temporary camera kick from recoil (read by CameraFollow).</summary>
    public float RecoilPitch { get; private set; }
    public float RecoilYaw { get; private set; }

    public int ConsecutiveShots { get; private set; }
    public bool Overheated => Time.time < overheatUntil;

    float speed;
    float barrierRadius;
    Bullet.Settings bulletSettings;
    GunSettings gun;
    float sensitivity, minPitch, maxPitch;

    float lastShotTime = -999f;
    float overheatUntil;

    Camera cam;
    GUIStyle crosshairStyle, hintStyle, barStyle;

    Vector3 AimDir => Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;

    public void Init(int maxHealth, float speed, float radius, float barrierRadius,
                     Bullet.Settings bulletSettings, GunSettings gun,
                     float mouseSensitivity, float startPitch, float minPitch, float maxPitch)
    {
        MaxHealth = maxHealth;
        Health = maxHealth;
        this.speed = speed;
        Radius = radius;
        this.barrierRadius = barrierRadius;
        this.bulletSettings = bulletSettings;
        this.gun = gun;
        sensitivity = mouseSensitivity;
        this.minPitch = minPitch;
        this.maxPitch = maxPitch;
        Pitch = startPitch;
        Yaw = 0f;
    }

    void Start()
    {
        cam = Camera.main;
    }

    void Update()
    {
        // Camera kick settles back smoothly.
        float settle = 1f - Mathf.Exp(-gun.recoilRecovery * Time.deltaTime);
        RecoilPitch = Mathf.Lerp(RecoilPitch, 0f, settle);
        RecoilYaw = Mathf.Lerp(RecoilYaw, 0f, settle);

        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying || gm.IsPaused) return;

        // The browser only lets a page capture the mouse after a click,
        // so the first click captures it instead of shooting.
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (GameInput.FirePressed()) Cursor.lockState = CursorLockMode.Locked;
        }
        else
        {
            Look();
            HandleGun();
        }

        Move(gm.Arena);
    }

    void Look()
    {
        Vector2 delta = GameInput.LookDelta() * sensitivity;
        Yaw = Mathf.Repeat(Yaw + delta.x, 360f);
        Pitch = Mathf.Clamp(Pitch - delta.y, minPitch, maxPitch);
        transform.rotation = Quaternion.Euler(0f, Yaw, 0f);
    }

    void HandleGun()
    {
        if (Overheated) return;

        // Burst over (gun cooled down, or trigger released long enough): start counting again.
        if (ConsecutiveShots >= gun.burstLimit || Time.time - lastShotTime > gun.burstResetTime)
            ConsecutiveShots = 0;

        // A click fires on the frame it goes down; holding keeps firing at the fire rate.
        bool trigger = GameInput.FirePressed() || GameInput.FireHeld();
        bool ready = Time.time - lastShotTime >= 1f / gun.fireRate;
        if (trigger && ready) Shoot();
    }

    void Shoot()
    {
        ConsecutiveShots++;
        lastShotTime = Time.time;

        // Spread grows with every consecutive shot.
        float spread = Mathf.Min(gun.maxSpread, gun.baseSpread + gun.spreadPerShot * (ConsecutiveShots - 1));
        Vector3 dir = Quaternion.Euler(0f, Yaw + Random.Range(-spread, spread), 0f) * Vector3.forward;

        Vector3 spawn = transform.position + dir * (Radius + bulletSettings.diameter * 0.5f);
        Bullet.Spawn(spawn, dir, bulletSettings);

        // Camera kick, also stronger the longer the burst.
        float burst = (float)ConsecutiveShots / gun.burstLimit;
        RecoilPitch += gun.recoilKick * (1f + burst * 1.5f);
        RecoilYaw += Random.Range(-1f, 1f) * gun.recoilKick * burst;

        if (ConsecutiveShots >= gun.burstLimit)
            overheatUntil = Time.time + gun.overheatCooldown;
    }

    void Move(Arena arena)
    {
        Vector2 input = GameInput.Move();
        // W/S = forward/back along the facing direction, A/D = strafe.
        Vector3 move = Quaternion.Euler(0f, Yaw, 0f) * new Vector3(input.x, 0f, input.y);
        Vector3 p = transform.position + move * speed * Time.deltaTime;
        Vector3 flat = new Vector3(p.x, 0f, p.z);

        // Stay outside the barrier ring (the hole is off-limits to the player).
        Vector3 fromHole = flat - arena.HoleCenter;
        float d = fromHole.magnitude;
        float minD = barrierRadius + Radius + 0.3f;
        if (d < minD) flat = arena.HoleCenter + (d > 0.001f ? fromHole / d : Vector3.forward) * minD;

        // Stay inside the diamond.
        flat = arena.ClampInside(flat, Radius);

        transform.position = new Vector3(flat.x, Radius, flat.z);
    }

    public void TakeDamage(int amount)
    {
        if (Health <= 0) return;
        Health = Mathf.Max(0, Health - amount);
        if (Health == 0 && GameManager.Instance != null)
            GameManager.Instance.Lose("The defender has fallen!");
    }

    void OnGUI()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying || gm.IsPaused || cam == null) return;

        if (crosshairStyle == null)
        {
            crosshairStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(Screen.height / 20f),
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
            crosshairStyle.normal.textColor = Color.white;
            hintStyle = new GUIStyle(crosshairStyle) { fontSize = Mathf.RoundToInt(Screen.height / 28f) };
            barStyle = new GUIStyle(crosshairStyle) { fontSize = Mathf.RoundToInt(Screen.height / 40f) };
        }

        // Crosshair where the bullets fly (they travel flat, at sphere height).
        Vector3 target = transform.position + AimDir * 15f;
        Vector3 sp = cam.WorldToScreenPoint(target);
        if (sp.z > 0f)
            GUI.Label(new Rect(sp.x - 30f, Screen.height - sp.y - 30f, 60f, 60f), "+", crosshairStyle);

        // Heat bar: fills with consecutive shots, red while cooling down.
        float bw = Screen.width * 0.25f, bh = Screen.height * 0.025f;
        Rect bar = new Rect((Screen.width - bw) * 0.5f, Screen.height * 0.9f, bw, bh);
        float fill = Overheated ? (overheatUntil - Time.time) / gun.overheatCooldown
                                : (float)ConsecutiveShots / gun.burstLimit;
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(bar, Texture2D.whiteTexture);
        GUI.color = Overheated ? new Color(1f, 0.25f, 0.2f) : Color.Lerp(Color.white, new Color(1f, 0.6f, 0.1f), fill);
        GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(fill), bar.height), Texture2D.whiteTexture);
        GUI.color = old;
        if (Overheated)
            GUI.Label(new Rect(bar.x, bar.y - bh * 1.6f, bar.width, bh * 1.5f), "COOLING", barStyle);

        if (Cursor.lockState != CursorLockMode.Locked)
            GUI.Label(new Rect(0f, Screen.height * 0.75f, Screen.width, 60f),
                      "Click to control the camera with the mouse (Esc to release)", hintStyle);
    }
}
