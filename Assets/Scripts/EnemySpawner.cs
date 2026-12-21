using UnityEngine;

/// <summary>
/// Spawns enemies in waves at random points along the two far walls of the diamond
/// (from the north tip down to the side corners at the middle of the stage).
///
/// Wave size: at the start each wave is a random number between waveMinStart and waveMaxStart.
/// Both limits are multiplied by endMultiplier ^ progress, so the waves grow exponentially
/// as the clock runs down (progress goes 0 -> 1 over the match).
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    public struct Settings
    {
        public float waveInterval;     // seconds between waves
        public int waveMinStart;       // smallest wave at the start
        public int waveMaxStart;       // biggest wave at the start
        public float endMultiplier;    // how many times bigger waves are at the very end
        public int maxAliveEnemies;    // safety cap so the browser stays smooth
        public float edgeRangeStart;   // 0 = north tip
        public float edgeRangeEnd;     // 1 = side corner (middle of the stage)

        public float enemyDiameter;
        public float enemySpeed;
        public int enemyHealth;
        public float barrierDps;
        public float chaseRadius;
        public Color enemyColor;
    }

    Settings s;
    float timer = 1.5f; // short grace period before the first wave

    /// <summary>Size of the last wave, shown for tuning/debugging.</summary>
    public int LastWaveSize { get; private set; }

    public void Init(Settings settings)
    {
        s = settings;
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer += s.waveInterval;

        float progress = 1f - gm.TimeRemaining / gm.MatchDuration; // 0 -> 1
        float growth = Mathf.Pow(s.endMultiplier, progress);        // 1 -> endMultiplier, exponentially
        int min = Mathf.Max(1, Mathf.RoundToInt(s.waveMinStart * growth));
        int max = Mathf.Max(min, Mathf.RoundToInt(s.waveMaxStart * growth));
        int count = Random.Range(min, max + 1); // max is inclusive

        int room = s.maxAliveEnemies - Enemy.Active.Count;
        count = Mathf.Min(count, Mathf.Max(0, room));
        LastWaveSize = count;

        for (int i = 0; i < count; i++) Spawn(gm.Arena);
    }

    void Spawn(Arena arena)
    {
        float r = s.enemyDiameter * 0.5f;
        Vector3 pos = arena.RandomFarEdgePoint(s.edgeRangeStart, s.edgeRangeEnd, r);
        pos.y = r;

        GameObject go = Shapes.Create(PrimitiveType.Sphere, "Enemy", s.enemyColor, pos, Vector3.one * s.enemyDiameter);
        go.AddComponent<Enemy>().Init(s.enemyHealth, s.enemySpeed, r, s.barrierDps, s.chaseRadius);
    }
}
