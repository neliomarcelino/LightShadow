using UnityEngine;

/// 1x1 tile: solid for Light when lit, solid for Shadow when dark.
[RequireComponent(typeof(BoxCollider), typeof(Renderer))]
public class ReactiveTile : MonoBehaviour {
    [SerializeField] Material litMaterial, darkMaterial;
    [SerializeField] float grace = 0.35f; // forgiving delay, also stops flicker at the light's edge

    BoxCollider box; Renderer rend; bool lit; float timer;

    void Awake() { box = GetComponent<BoxCollider>(); rend = GetComponent<Renderer>(); }
    void Start() => Apply(Glow.IsLit(transform.position));

    void FixedUpdate() {
        bool now = Glow.IsLit(transform.position);
        timer = now == lit ? 0f : timer + Time.fixedDeltaTime;
        if (timer >= grace && !WouldTrap(now)) Apply(now);
    }

    // Never turn solid around a player who is inside the tile
    bool WouldTrap(bool toLit) => Physics.CheckBox(box.bounds.center, box.bounds.extents * 0.95f,
        Quaternion.identity, 1 << (toLit ? Layers.PlayerLight : Layers.PlayerShadow));

    void Apply(bool value) {
        (lit, timer) = (value, 0f);
        gameObject.layer = lit ? Layers.TileLit : Layers.TileDark;
        rend.sharedMaterial = lit ? litMaterial : darkMaterial;
    }
}
