using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Follows the midpoint of the players and zooms out as they separate.
public class CoopCamera : MonoBehaviour {
    [SerializeField] float minDistance = 14f, zoomPerUnit = 0.7f, smooth = 4f, minY = 2f;
    readonly List<Transform> targets = new();

    public void Add(Transform t) => targets.Add(t);

    void LateUpdate() {
        if (targets.Count == 0) return;
        var b = new Bounds(targets[0].position, Vector3.zero);
        foreach (var t in targets.Skip(1)) b.Encapsulate(t.position);
        var goal = new Vector3(b.center.x, Mathf.Max(b.center.y + 1f, minY),
            -(minDistance + b.size.magnitude * zoomPerUnit));
        transform.position = Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-smooth * Time.deltaTime));
    }
}
