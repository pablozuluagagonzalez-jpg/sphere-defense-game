using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Green sphere.
///  - Heads for the barrier. It only goes after the player if the player is within chase range
///    AND closer to it than the barrier is.
///  - Once it touches the barrier it latches on: it never leaves to chase the player again and
///    keeps chipping away at the barrier. Latched enemies hold their spot against the crowd.
///  - If the barrier is down and it reaches the hole: game over.
///  - Touching the player deals 1 damage and destroys the enemy.
///  - When time runs out it retreats to the north tip and disappears.
/// </summary>
public class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> Active = new List<Enemy>();

    public float Radius { get; private set; }
    public bool IsDead { get; private set; }
    /// <summary>True once this enemy has reached the barrier; it stays there from then on.</summary>
    public bool Latched { get; private set; }

    int health;
    float speed;
    float barrierDps;
    float chaseRadius;

    public void Init(int health, float speed, float radius, float barrierDps, float chaseRadius)
    {
        this.health = health;
        this.speed = speed;
        Radius = radius;
        this.barrierDps = barrierDps;
        this.chaseRadius = chaseRadius;
    }

    void OnEnable() => Active.Add(this);
    void OnDisable() => Active.Remove(this);

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || IsDead) return;

        float dt = Time.deltaTime;
        Vector3 pos = transform.position;
        Vector3 flat = new Vector3(pos.x, 0f, pos.z);

        if (gm.State == GameState.Won) { Retreat(gm, flat, dt); return; }
        if (gm.State == GameState.Lost) return; // freeze in place

        Arena arena = gm.Arena;
        PlayerController player = gm.Player;
        Barrier barrier = gm.Barrier;
        bool barrierUp = barrier != null && barrier.IsStanding;

        Vector3 playerFlat = Vector3.zero;
        if (player != null)
            playerFlat = new Vector3(player.transform.position.x, 0f, player.transform.position.z);

        // --- Choose target. Default: the hole (which means the barrier while it stands).
        Vector3 target = arena.HoleCenter;
        if (!Latched && player != null)
        {
            float toPlayer = (playerFlat - flat).magnitude;
            float toObjective = barrierUp
                ? (flat - barrier.Center).magnitude - (barrier.Radius + barrier.Thickness * 0.5f)
                : (flat - arena.HoleCenter).magnitude;
            // Only divert when the player is close AND closer than the barrier/hole.
            if (toPlayer < chaseRadius && toPlayer < toObjective) target = playerFlat;
        }

        Vector3 toTarget = target - flat;
        Vector3 dir = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector3.zero;
        Vector3 next = flat + dir * speed * dt;

        // --- Separation so the horde spreads around the barrier instead of stacking.
        // Latched enemies are only nudged by other latched ones (to spread along the ring),
        // so newcomers can't shove them off the barrier.
        Vector3 push = Vector3.zero;
        for (int i = 0; i < Active.Count; i++)
        {
            Enemy o = Active[i];
            if (o == this || o.IsDead) continue;
            if (Latched && !o.Latched) continue;
            Vector3 d = next - new Vector3(o.transform.position.x, 0f, o.transform.position.z);
            float minDist = Radius + o.Radius;
            float sq = d.sqrMagnitude;
            if (sq < minDist * minDist && sq > 0.000001f)
            {
                float dist = Mathf.Sqrt(sq);
                push += d / dist * (minDist - dist);
            }
        }
        next += push * 0.5f;
        next = arena.ClampInside(next, Radius); // crowding can't push enemies off the stage

        // --- Barrier: block movement, latch on contact, damage it while pressed against it.
        if (barrierUp)
        {
            float stopDist = barrier.Radius + barrier.Thickness * 0.5f + Radius;
            Vector3 fromCenter = next - barrier.Center;
            float d = fromCenter.magnitude;
            if (d <= stopDist + 0.05f)
            {
                Latched = true;
                next = barrier.Center + (d > 0.001f ? fromCenter / d : Vector3.forward) * stopDist;
                barrier.TakeDamage(barrierDps * dt);
            }
        }

        // --- Player contact.
        if (player != null && (next - playerFlat).sqrMagnitude < (Radius + player.Radius) * (Radius + player.Radius))
        {
            player.TakeDamage(1);
            Die(false);
            return;
        }

        // --- Reached the hole (only possible once the barrier is down).
        if (!barrierUp && (next - arena.HoleCenter).magnitude < arena.HoleRadius)
        {
            gm.Lose("The enemies got into the hole!");
            transform.position = new Vector3(next.x, -Radius, next.z); // drop in
            return;
        }

        transform.position = new Vector3(next.x, Radius, next.z);
    }

    // Run back to the north tip they came from and vanish there.
    void Retreat(GameManager gm, Vector3 flat, float dt)
    {
        Vector3 toTip = gm.Arena.NorthTip - flat;
        if (toTip.magnitude < 1.5f) { Destroy(gameObject); return; }
        flat += toTip.normalized * speed * dt;
        transform.position = new Vector3(flat.x, Radius, flat.z);
    }

    public void TakeDamage(int amount)
    {
        if (IsDead) return;
        health -= amount;
        if (health <= 0) Die(true);
    }

    void Die(bool countAsKill)
    {
        IsDead = true;
        if (countAsKill && GameManager.Instance != null) GameManager.Instance.AddKill();
        Destroy(gameObject);
    }
}
