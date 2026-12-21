using UnityEngine;

/// <summary>
/// Ring of wall segments around the hole. Has 150 HP; every enemy pressed against it
/// deals damage per second, so the more enemies crowd it, the faster it falls.
/// Its colour fades from cyan to red as it weakens; at 0 HP the segments vanish.
/// </summary>
public class Barrier : MonoBehaviour
{
    public float Radius { get; private set; }
    public float Thickness { get; private set; }
    public int MaxHealth { get; private set; }
    public bool IsStanding => health > 0f;
    public int HealthDisplay => Mathf.CeilToInt(health);

    float health;
    Material material;
    static readonly Color FullColor = new Color(0.3f, 0.85f, 1f);
    static readonly Color LowColor = new Color(1f, 0.2f, 0.15f);

    /// <summary>Centre of the ring on the ground (the barrier object sits on the hole).</summary>
    public Vector3 Center => new Vector3(transform.position.x, 0f, transform.position.z);

    public void Build(float radius, float thickness, float height, int maxHealth, int segments)
    {
        Radius = radius;
        Thickness = thickness;
        MaxHealth = maxHealth;
        health = maxHealth;

        float segWidth = 2f * Mathf.PI * radius / segments * 1.05f; // slight overlap, no gaps
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            Vector3 pos = new Vector3(Mathf.Cos(a) * radius, height * 0.5f, Mathf.Sin(a) * radius);
            GameObject seg = Shapes.Create(PrimitiveType.Cube, "BarrierSegment", FullColor,
                                           pos, new Vector3(segWidth, height, thickness), transform);
            Vector3 inward = new Vector3(-pos.x, 0f, -pos.z).normalized;
            seg.transform.localRotation = Quaternion.LookRotation(inward, Vector3.up);

            // One private material for all segments so we can recolour the whole ring at once.
            Renderer r = seg.GetComponent<Renderer>();
            if (material == null) material = new Material(r.sharedMaterial) { color = FullColor };
            r.sharedMaterial = material;
        }
    }

    public void TakeDamage(float amount)
    {
        if (!IsStanding) return;
        health = Mathf.Max(0f, health - amount);
        material.color = Color.Lerp(LowColor, FullColor, health / MaxHealth);

        if (!IsStanding)
        {
            foreach (Transform child in transform) child.gameObject.SetActive(false);
        }
    }
}
