using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(PlayerInput), typeof(Collider))]
public class Player : MonoBehaviour {
    [SerializeField] float speed = 7f, jump = 9f, groundDist = 1.1f;
    [SerializeField] float killY = -10f, bubbleSpeed = 12f, grabRange = 1.6f;

    Role role; Rigidbody rb; Collider col; Transform lantern; FixedJoint grab;
    Vector3 safe; float x; bool bubbled;

    // Called by CoopManager when a player joins
    public void Setup(Role r, Vector3 spawn, Transform lanternRef) {
        (role, safe, rb, col) = (r, spawn, GetComponent<Rigidbody>(), GetComponent<Collider>());
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        transform.position = spawn;
        GetComponent<Renderer>().material.color = r == Role.Light ? new Color(1f, 0.8f, 0.3f) : new Color(0.55f, 0.35f, 1f);
        gameObject.layer = r == Role.Light ? Layers.PlayerLight : Layers.PlayerShadow;
        if (r == Role.Light) { lantern = lanternRef; Hold(true); }
    }

    // --- Input (PlayerInput Behavior: Send Messages; actions: Move, Jump, Interact) ---
    void OnMove(InputValue v) => x = v.Get<Vector2>().x;
    void OnJump() {
        if (!bubbled && Grounded(out _)) rb.AddForce(Vector3.up * jump, ForceMode.VelocityChange);
    }
    void OnInteract() {
        if (bubbled) return;
        if (role == Role.Light) Hold(lantern.parent != transform); // hang it here, or recall it
        else ToggleGrab();
    }

    void Hold(bool held) {
        lantern.SetParent(held ? transform : null);
        if (held) lantern.localPosition = Vector3.up * 0.5f;
    }

    void ToggleGrab() {
        if (grab) { Destroy(grab); return; }
        var crate = Physics.OverlapSphere(transform.position, grabRange, Layers.BlockerMask)
            .Where(c => c.attachedRigidbody)
            .OrderBy(c => (c.transform.position - transform.position).sqrMagnitude)
            .FirstOrDefault();
        if (crate) (grab = gameObject.AddComponent<FixedJoint>()).connectedBody = crate.attachedRigidbody;
    }

    bool Grounded(out RaycastHit hit) =>
        Physics.Raycast(transform.position, Vector3.down, out hit, groundDist, Layers.GroundFor(role));

    void FixedUpdate() {
        if (!rb) return;
        if (bubbled) { Float(); return; }
        if (Grounded(out var hit) && hit.collider.gameObject.layer == Layers.Neutral) safe = transform.position;
        rb.AddForce(Vector3.right * ((x * speed - rb.linearVelocity.x) * 10f), ForceMode.Acceleration);
        if (transform.position.y < killY) SetBubble(true);
    }

    // Fell: float back to the last neutral ground, which is solid for both players
    void Float() {
        rb.MovePosition(Vector3.MoveTowards(rb.position, safe, bubbleSpeed * Time.fixedDeltaTime));
        if ((rb.position - safe).sqrMagnitude < 0.01f) SetBubble(false);
    }

    void SetBubble(bool on) {
        if (on && grab) Destroy(grab);
        if (on) rb.linearVelocity = Vector3.zero;
        (bubbled, rb.isKinematic, col.enabled) = (on, on, !on);
    }
}
