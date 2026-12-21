using UnityEngine;

/// <summary>
/// ENTRY POINT. Put this on one empty GameObject in your scene and press Play.
/// It builds the whole level at runtime (diamond stage, hole, barrier, player, spawner,
/// follow camera, HUD), so no prefabs or manual scene setup are needed.
/// Every gameplay number is exposed here so you can tune it from the Inspector.
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    [Header("Match")]
    [Tooltip("Seconds the player must survive (3 minutes).")]
    public float matchDuration = 180f;
    [Tooltip("Address of the bug tracker web page (the Python API). B in game opens it.")]
    public string bugTrackerUrl = "http://127.0.0.1:8000/";

    [Header("Diamond stage")]
    [Tooltip("Half the width of the diamond (centre to the left/right corner).")]
    public float arenaHalfWidth = 16f;
    [Tooltip("Half the length of the diamond (centre to the north/south tip).")]
    public float arenaHalfLength = 30f;
    [Tooltip("Distance from the hole centre to the side walls. Smaller = hole sits deeper in the south tip.")]
    public float holeEdgeClearance = 4.5f;
    public float wallHeight = 0.6f;

    [Header("Hole & barrier")]
    public float holeRadius = 2f;
    public float barrierRadius = 3.5f;
    public float barrierThickness = 0.4f;
    public float barrierHeight = 1.2f;
    public int barrierSegments = 28;
    public int barrierMaxHealth = 150;

    [Header("Over-the-shoulder camera")]
    [Tooltip("How far behind the sphere the camera sits.")]
    public float cameraDistance = 7f;
    [Tooltip("Camera aim point above the sphere's centre. 0 = sphere exactly in the middle of the screen.")]
    public float cameraLookHeight = 0.5f;
    [Tooltip("Degrees turned per pixel of mouse movement.")]
    public float mouseSensitivity = 0.15f;
    [Tooltip("Starting camera tilt (degrees looking down).")]
    public float cameraStartPitch = 18f;
    public float cameraMinPitch = 5f;
    public float cameraMaxPitch = 50f;

    [Header("Player (blue)")]
    public int playerMaxHealth = 30;
    [Tooltip("Slower than the enemies on purpose.")]
    public float playerSpeed = 4f;
    public float playerDiameter = 1.5f;

    [Header("Machine gun")]
    [Tooltip("Shots per second while the fire button is held. A single click fires one shot.")]
    public float fireRate = 12f;
    [Tooltip("Consecutive shots before the gun overheats.")]
    public int burstLimit = 15;
    [Tooltip("Seconds the gun can't fire after overheating.")]
    public float overheatCooldown = 1.2f;
    [Tooltip("Stop firing this long and the consecutive-shot count resets.")]
    public float burstResetTime = 0.3f;
    [Tooltip("Random spread (degrees) on the first shot of a burst.")]
    public float baseSpread = 0.5f;
    [Tooltip("Extra spread added by each consecutive shot.")]
    public float spreadPerShot = 0.5f;
    public float maxSpread = 7f;
    [Tooltip("Camera kick per shot (degrees). Grows the longer the burst.")]
    public float recoilKick = 0.35f;
    [Tooltip("How quickly the camera settles after recoil.")]
    public float recoilRecovery = 10f;

    [Header("Bullets (grey)")]
    public float bulletDiameter = 0.3f;
    public float bulletStartSpeed = 20f;
    public float bulletMaxSpeed = 70f;
    [Tooltip("Time to accelerate from start speed to max speed.")]
    public float bulletAccelTime = 1f;
    public float bulletLifetime = 1.5f;
    public int bulletDamage = 1;

    [Header("Enemies (green)")]
    public int enemyHealth = 1;
    [Tooltip("Faster than the player on purpose.")]
    public float enemySpeed = 5.5f;
    [Tooltip("Smaller than the player, bigger than a bullet.")]
    public float enemyDiameter = 0.9f;
    [Tooltip("Barrier damage per second for EACH enemy pressed against it.")]
    public float enemyBarrierDps = 1f;
    [Tooltip("Enemies closer than this to the player go after the player instead of the hole.")]
    public float enemyChaseRadius = 4f;

    [Header("Enemy waves")]
    [Tooltip("Seconds between waves.")]
    public float waveInterval = 2.5f;
    [Tooltip("Smallest wave at the start of the match (random between min and max).")]
    public int waveMinStart = 1;
    [Tooltip("Biggest wave at the start of the match.")]
    public int waveMaxStart = 3;
    [Tooltip("Waves grow exponentially; at the end they are this many times bigger (e.g. 6 = 6-18 enemies per wave).")]
    public float waveEndMultiplier = 6f;
    [Tooltip("Safety cap on enemies alive at once, to keep the browser smooth.")]
    public int maxAliveEnemies = 150;
    [Tooltip("Where along the far walls enemies appear: 0 = north tip, 1 = side corner at the middle of the stage.")]
    [Range(0f, 1f)] public float spawnEdgeStart = 0f;
    [Range(0f, 1f)] public float spawnEdgeEnd = 1f;

    static readonly Color PlayerColor = new Color(0.15f, 0.35f, 1f);
    static readonly Color BulletColor = new Color(0.6f, 0.6f, 0.6f);
    static readonly Color EnemyColor = new Color(0.2f, 0.85f, 0.25f);
    static readonly Color GroundColor = new Color(0.45f, 0.38f, 0.3f);
    static readonly Color WallColor = new Color(0.3f, 0.25f, 0.2f);

    void Awake()
    {
        Arena arena = new Arena(arenaHalfWidth, arenaHalfLength, holeRadius, holeEdgeClearance);

        GameManager gm = gameObject.AddComponent<GameManager>();
        gm.Init(matchDuration, arena);

        BuildStage(arena);

        // Hole, near the south (narrow) tip.
        Shapes.Create(PrimitiveType.Cylinder, "Hole", Color.black,
                      arena.HoleCenter + new Vector3(0f, 0.005f, 0f),
                      new Vector3(holeRadius * 2f, 0.01f, holeRadius * 2f));

        // Barrier around the hole.
        GameObject barrierGo = new GameObject("Barrier");
        barrierGo.transform.position = arena.HoleCenter;
        Barrier barrier = barrierGo.AddComponent<Barrier>();
        barrier.Build(barrierRadius, barrierThickness, barrierHeight, barrierMaxHealth, barrierSegments);
        gm.Barrier = barrier;

        // Player, just north of the barrier, facing the incoming horde.
        float pr = playerDiameter * 0.5f;
        Vector3 playerStart = arena.HoleCenter + Vector3.forward * (barrierRadius + 3f);
        playerStart.y = pr;
        GameObject player = Shapes.Create(PrimitiveType.Sphere, "Player", PlayerColor,
                                          playerStart, Vector3.one * playerDiameter);
        // Small "barrel" so you can see where you are aiming.
        Shapes.Create(PrimitiveType.Cube, "Barrel", new Color(0.05f, 0.1f, 0.4f),
                      new Vector3(0f, 0f, 0.5f), new Vector3(0.25f, 0.25f, 0.5f), player.transform);

        var bullet = new Bullet.Settings
        {
            diameter = bulletDiameter,
            startSpeed = bulletStartSpeed,
            maxSpeed = bulletMaxSpeed,
            accelTime = bulletAccelTime,
            lifetime = bulletLifetime,
            damage = bulletDamage,
            color = BulletColor
        };
        PlayerController pc = player.AddComponent<PlayerController>();
        var gun = new PlayerController.GunSettings
        {
            fireRate = fireRate,
            burstLimit = burstLimit,
            overheatCooldown = overheatCooldown,
            burstResetTime = burstResetTime,
            baseSpread = baseSpread,
            spreadPerShot = spreadPerShot,
            maxSpread = maxSpread,
            recoilKick = recoilKick,
            recoilRecovery = recoilRecovery
        };
        pc.Init(playerMaxHealth, playerSpeed, pr, barrierRadius, bullet, gun,
                mouseSensitivity, cameraStartPitch, cameraMinPitch, cameraMaxPitch);
        gm.Player = pc;

        // Spawner (along the far walls, opposite the hole).
        new GameObject("EnemySpawner").AddComponent<EnemySpawner>().Init(new EnemySpawner.Settings
        {
            waveInterval = waveInterval,
            waveMinStart = waveMinStart,
            waveMaxStart = waveMaxStart,
            endMultiplier = waveEndMultiplier,
            maxAliveEnemies = maxAliveEnemies,
            edgeRangeStart = spawnEdgeStart,
            edgeRangeEnd = spawnEdgeEnd,
            enemyDiameter = enemyDiameter,
            enemySpeed = enemySpeed,
            enemyHealth = enemyHealth,
            barrierDps = enemyBarrierDps,
            chaseRadius = enemyChaseRadius,
            enemyColor = EnemyColor
        });

        // In-game bug reporting (B key / end-screen button).
        gameObject.AddComponent<BugReporter>().Init(bugTrackerUrl);

        SetupCameraAndLight(pc);
    }

    void BuildStage(Arena arena)
    {
        // Ground: a square slab turned 45 degrees inside a parent that is stretched
        // to the diamond's width and length. That turns the square into a diamond.
        GameObject ground = new GameObject("Ground");
        ground.transform.position = new Vector3(0f, -0.05f, 0f);
        ground.transform.localScale = new Vector3(arena.HalfWidth, 1f, arena.HalfLength);
        GameObject slab = Shapes.Create(PrimitiveType.Cube, "GroundSlab", GroundColor,
                                        Vector3.zero, new Vector3(Mathf.Sqrt(2f), 0.1f, Mathf.Sqrt(2f)),
                                        ground.transform);
        slab.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

        // Low walls along the four edges so the shape is easy to read.
        Vector3[] corners =
        {
            arena.NorthTip,
            new Vector3(arena.HalfWidth, 0f, 0f),
            arena.SouthTip,
            new Vector3(-arena.HalfWidth, 0f, 0f)
        };
        const float wallThickness = 0.3f;
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = corners[i];
            Vector3 b = corners[(i + 1) % 4];
            Vector3 along = b - a;
            Vector3 mid = (a + b) * 0.5f;
            Vector3 outward = mid.normalized; // the diamond is centred on the origin
            Vector3 outNormal = Vector3.Cross(Vector3.up, along).normalized;
            if (Vector3.Dot(outNormal, outward) < 0f) outNormal = -outNormal;

            GameObject wall = Shapes.Create(PrimitiveType.Cube, "Wall", WallColor,
                                            mid + outNormal * (wallThickness * 0.5f) + Vector3.up * (wallHeight * 0.5f),
                                            new Vector3(wallThickness, wallHeight, along.magnitude + wallThickness));
            wall.transform.rotation = Quaternion.LookRotation(along, Vector3.up);
        }
    }

    void SetupCameraAndLight(PlayerController player)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
        }
        cam.fieldOfView = 60f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.09f, 0.12f);
        cam.gameObject.AddComponent<CameraFollow>()
            .Init(player, cameraDistance, cameraLookHeight);

        bool hasLight = FindAnyObjectByType<Light>() != null;
        if (!hasLight)
        {
            Light sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }
    }
}
