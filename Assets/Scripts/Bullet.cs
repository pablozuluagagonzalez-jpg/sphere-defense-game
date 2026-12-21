using UnityEngine;

/// <summary>
/// Small grey sphere. Travels in a straight line along its forward vector,
/// accelerating from slow to fast over 1 second (ease-in). Deals 1 damage on hit.
/// </summary>
public class Bullet : MonoBehaviour
{
    [System.Serializable]
    public struct Settings
    {
        public float diameter;
        public float startSpeed;
        public float maxSpeed;
        public float accelTime;   // seconds to go from startSpeed to maxSpeed
        public float lifetime;
        public int damage;
        public Color color;
    }

    Settings s;
    Vector3 dir;
    float age;
    float radius;

    public static Bullet Spawn(Vector3 position, Vector3 direction, Settings settings)
    {
        GameObject go = Shapes.Create(PrimitiveType.Sphere, "Bullet", settings.color,
                                      position, Vector3.one * settings.diameter);
        Bullet b = go.AddComponent<Bullet>();
        b.s = settings;
        b.dir = direction.normalized;
        b.radius = settings.diameter * 0.5f;
        go.transform.rotation = Quaternion.LookRotation(b.dir, Vector3.up);
        return b;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        if (age >= s.lifetime) { Destroy(gameObject); return; }

        // Progressive speed: slow -> fast within accelTime (1 s), then stays at max.
        float t = Mathf.Clamp01(age / s.accelTime);
        float speed = Mathf.Lerp(s.startSpeed, s.maxSpeed, t * t);

        Vector3 from = transform.position;
        Vector3 to = from + dir * speed * dt;

        // Swept hit test (segment vs sphere) so fast bullets never tunnel through enemies.
        var enemies = Enemy.Active;
        for (int i = 0; i < enemies.Count; i++)
        {
            Enemy e = enemies[i];
            if (e.IsDead) continue;
            float hitDist = e.Radius + radius;
            if (DistancePointToSegmentSqr(e.transform.position, from, to) <= hitDist * hitDist)
            {
                e.TakeDamage(s.damage);
                Destroy(gameObject);
                return;
            }
        }

        transform.position = to;

        GameManager gm = GameManager.Instance;
        if (gm != null && !gm.Arena.IsInside(to, 3f))
            Destroy(gameObject);
    }

    static float DistancePointToSegmentSqr(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float len = ab.sqrMagnitude;
        float t = len > 0f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / len) : 0f;
        return (a + ab * t - p).sqrMagnitude;
    }
}
