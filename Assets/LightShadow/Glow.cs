using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Gameplay light: decides what counts as lit. Keep the visual Light's range equal to radius.
public class Glow : MonoBehaviour {
    static readonly HashSet<Glow> All = new();

    [SerializeField] float radius = 5f;
    [SerializeField] Light visual;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);
    void OnValidate() { if (visual) visual.range = radius; }

    bool Reaches(Vector3 p) =>
        ((Vector2)(p - transform.position)).sqrMagnitude <= radius * radius
        && !Physics.Linecast(transform.position, p, Layers.BlockerMask);

    public static bool IsLit(Vector3 p) => All.Any(g => g.Reaches(p));
}
