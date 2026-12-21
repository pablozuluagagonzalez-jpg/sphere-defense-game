using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Creates coloured primitive shapes at runtime so the first iteration needs no prefabs.
/// Colliders are removed: all gameplay collision is done with simple distance math,
/// which is cheap and predictable in WebGL.
/// </summary>
public static class Shapes
{
    static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();

    // A real material asset at Assets/Resources/ShapeMaterial.mat. Because it is an asset,
    // Unity includes its shader in the build. Materials created only in code are not counted,
    // so Web builds strip their shader and everything renders magenta.
    const string TemplatePath = "ShapeMaterial";
    static Material template;
    static bool warned;

    static Material Template(Material fallback)
    {
        if (template == null) template = Resources.Load<Material>(TemplatePath);
        if (template == null)
        {
            if (!warned)
            {
                Debug.LogWarning("Shapes: create a material at Assets/Resources/ShapeMaterial.mat, " +
                                 "or Web builds will render everything magenta.");
                warned = true;
            }
            return fallback;
        }
        return template;
    }

    public static GameObject Create(PrimitiveType type, string name, Color color,
                                    Vector3 position, Vector3 scale, Transform parent = null)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;

        Collider col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);

        Renderer r = go.GetComponent<Renderer>();
        r.sharedMaterial = GetMaterial(color, r.sharedMaterial);

        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        return go;
    }

    /// <summary>
    /// Copies the ShapeMaterial asset (or the primitive's default material if it is missing)
    /// and tints it. Works with both the Built-in pipeline and URP.
    /// Materials of the same colour are shared to keep draw calls batched.
    /// </summary>
    public static Material GetMaterial(Color color, Material template)
    {
        if (cache.TryGetValue(color, out Material m) && m != null) return m;
        m = new Material(Template(template)) { color = color };
        cache[color] = m;
        return m;
    }
}
