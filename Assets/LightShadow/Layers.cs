using UnityEngine;

/// Create these layers in Project Settings > Tags and Layers.
public static class Layers {
    public static int Neutral => LayerMask.NameToLayer("Neutral");
    public static int Blocker => LayerMask.NameToLayer("Blocker");
    public static int TileLit => LayerMask.NameToLayer("TileLit");
    public static int TileDark => LayerMask.NameToLayer("TileDark");
    public static int PlayerLight => LayerMask.NameToLayer("PlayerLight");
    public static int PlayerShadow => LayerMask.NameToLayer("PlayerShadow");

    public static int BlockerMask => 1 << Blocker;
    public static int GroundFor(Role r) =>
        1 << Neutral | 1 << Blocker | 1 << (r == Role.Light ? TileLit : TileDark);

    public static void SetupCollisions() {
        Physics.IgnoreLayerCollision(TileLit, PlayerShadow);
        Physics.IgnoreLayerCollision(TileDark, PlayerLight);
        Physics.IgnoreLayerCollision(PlayerLight, PlayerShadow);
    }
}

public enum Role { Light, Shadow }
