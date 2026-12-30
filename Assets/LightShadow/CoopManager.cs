using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

/// Lets two players join on any mix of gamepads and one shared keyboard.
public class CoopManager : MonoBehaviour {
    [SerializeField] GameObject playerPrefab;
    [SerializeField] Transform[] spawns = new Transform[2];
    [SerializeField] Transform lantern;
    [SerializeField] CoopCamera coopCamera;
    int count;

    void Awake() {
        Layers.SetupCollisions();
        Physics.gravity = Vector3.down * 25f; // snappier jumps, about 1.6 units high
    }

    void Update() {
        if (count >= 2) return;
        if (Keyboard.current is { } kb) {
            if (kb.wKey.wasPressedThisFrame) Join("KeyboardLeft", kb);
            if (kb.upArrowKey.wasPressedThisFrame) Join("KeyboardRight", kb);
        }
        foreach (var pad in Gamepad.all.Where(p => p.buttonSouth.wasPressedThisFrame)) Join("Gamepad", pad);
    }

    void Join(string scheme, InputDevice device) {
        bool taken = PlayerInput.all.Any(p => p.currentControlScheme == scheme && p.devices.Contains(device));
        if (count >= 2 || taken) return;
        var input = PlayerInput.Instantiate(playerPrefab, count, scheme, -1, device);
        input.GetComponent<Player>().Setup((Role)count, spawns[count].position, lantern);
        coopCamera.Add(input.transform);
        count++;
    }

    void OnGUI() {
        if (count < 2) GUI.Label(new Rect(20, 20, 700, 60),
            $"Player {count + 1} ({(Role)count}): press W, Up Arrow or the bottom gamepad button to join",
            new GUIStyle(GUI.skin.label) { fontSize = 20 });
    }
}
