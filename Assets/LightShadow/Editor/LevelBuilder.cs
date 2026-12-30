using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

/// Menu: Light and Shadow > Build Test Level. Creates layers, materials, player prefab and a playable scene.
public static class LevelBuilder {
    const string Dir = "Assets/LightShadowGenerated";

    [MenuItem("Light and Shadow/Build Test Level")]
    static void Build() {
        if (EditorApplication.isPlaying) { Debug.LogError("Stop Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var controls = AssetDatabase.FindAssets("LightShadowControls")
            .Select(g => AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetDatabase.GUIDToAssetPath(g)))
            .FirstOrDefault(a => a);
        if (!controls) { Debug.LogError("LightShadowControls.inputactions not found. Import the whole LightShadow folder."); return; }

        AddLayers("Neutral", "Blocker", "TileLit", "TileDark", "PlayerLight", "PlayerShadow");
        if (LayerMask.NameToLayer("PlayerShadow") < 0) { Debug.LogError("Layers were just created. Run Build Test Level once more."); return; }
        Directory.CreateDirectory(Dir);
        AssetDatabase.Refresh();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Material grey = Mat("Neutral", new Color(.45f, .45f, .5f)), lit = Mat("Lit", new Color(1f, .85f, .4f)),
            dark = Mat("Dark", new Color(.3f, .2f, .55f)), wood = Mat("Crate", new Color(.5f, .3f, .15f));
        var prefab = PlayerPrefab(controls, grey);

        // Tops of the floors sit at y = 0
        Box("Start ground", -7, -.5f, 14, 1, "Neutral", grey);
        Box("Left wall", -14.5f, 4, 1, 10, "Neutral", grey);
        for (int i = 0; i < 8; i++) Tile($"Bridge {i}", i + .5f, -.5f, lit, dark);
        Box("Far ground", 21, -.5f, 26, 1, "Neutral", grey);
        for (int i = 0; i < 5; i++) Tile($"Wall {i}", 24.5f, i + .5f, lit, dark);

        var crate = Box("Crate", -4, .6f, 1.2f, 1.2f, "Blocker", wood).AddComponent<Rigidbody>();
        crate.mass = 3;
        crate.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;

        var lantern = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        lantern.name = "Lantern";
        Object.DestroyImmediate(lantern.GetComponent<Collider>());
        lantern.transform.position = new Vector3(-9, 1.5f, 0);
        lantern.transform.localScale = Vector3.one * .4f;
        lantern.GetComponent<Renderer>().sharedMaterial = lit;
        var bulb = NewLight("Bulb", LightType.Point, new Color(1f, .85f, .5f), 25);
        bulb.range = 5;
        bulb.transform.SetParent(lantern.transform);
        bulb.transform.position = lantern.transform.position + Vector3.back * 1.5f;
        Set(lantern.AddComponent<Glow>(), ("visual", bulb));

        var moon = NewLight("Moon", LightType.Directional, new Color(.6f, .7f, 1f), .6f);
        moon.transform.rotation = Quaternion.Euler(40, 20, 0);

        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(CoopCamera)) { tag = "MainCamera" };
        cam.transform.position = new Vector3(-6, 2.5f, -16);
        cam.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
        cam.GetComponent<Camera>().backgroundColor = new Color(.05f, .05f, .1f);

        var manager = new GameObject("CoopManager").AddComponent<CoopManager>();
        Set(manager, ("playerPrefab", prefab), ("lantern", lantern.transform), ("coopCamera", cam.GetComponent<CoopCamera>()));
        var so = new SerializedObject(manager);
        var spawns = so.FindProperty("spawns");
        spawns.arraySize = 2;
        for (int i = 0; i < 2; i++) {
            var s = new GameObject($"Spawn {(Role)i}").transform;
            s.position = new Vector3(-9 - 2 * i, 1.1f, 0);
            spawns.GetArrayElementAtIndex(i).objectReferenceValue = s;
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), $"{Dir}/Level1.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("Level built. Press Play.");
    }

    static GameObject PlayerPrefab(InputActionAsset controls, Material mat) {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        // No friction, so players don't stick to walls
        var slip = new PhysicsMaterial { dynamicFriction = 0, staticFriction = 0, frictionCombine = PhysicsMaterialCombine.Minimum };
        AssetDatabase.CreateAsset(slip, $"{Dir}/Slippery.physicMaterial");
        go.GetComponent<Collider>().sharedMaterial = slip;
        go.AddComponent<Rigidbody>().interpolation = RigidbodyInterpolation.Interpolate;
        var input = go.AddComponent<PlayerInput>();
        input.actions = controls;
        input.defaultActionMap = "Player";
        input.neverAutoSwitchControlSchemes = true;
        input.notificationBehavior = PlayerNotifications.SendMessages;
        go.AddComponent<Player>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{Dir}/Player.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject Box(string name, float x, float y, float w, float h, string layer, Material mat) {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        (go.name, go.layer) = (name, LayerMask.NameToLayer(layer));
        go.transform.position = new Vector3(x, y, 0);
        go.transform.localScale = new Vector3(w, h, 2);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static void Tile(string name, float x, float y, Material lit, Material dark) =>
        Set(Box(name, x, y, 1, 1, "TileDark", dark).AddComponent<ReactiveTile>(), ("litMaterial", lit), ("darkMaterial", dark));

    static Light NewLight(string name, LightType type, Color color, float intensity) {
        var l = new GameObject(name).AddComponent<Light>();
        (l.type, l.color, l.intensity) = (type, color, intensity);
        return l;
    }

    static Material Mat(string name, Color color) {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var m = new Material(shader ? shader : Shader.Find("Standard")) { color = color };
        AssetDatabase.CreateAsset(m, $"{Dir}/{name}.mat");
        return m;
    }

    static void Set(Object target, params (string name, Object value)[] fields) {
        var so = new SerializedObject(target);
        foreach (var (name, value) in fields) so.FindProperty(name).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AddLayers(params string[] names) {
        var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = so.FindProperty("layers");
        foreach (var name in names.Where(n => LayerMask.NameToLayer(n) < 0)) {
            int free = Enumerable.Range(6, 26).First(i => layers.GetArrayElementAtIndex(i).stringValue == "");
            layers.GetArrayElementAtIndex(free).stringValue = name;
        }
        so.ApplyModifiedProperties();
    }
}
