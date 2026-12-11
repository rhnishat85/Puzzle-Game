using UnityEngine;

// A floor switch. Red = empty, green = a crate is on it. LevelManager checks it every frame.
public class PressurePlate : MonoBehaviour
{
    static readonly Color IdlePad = new Color(0.92f, 0.3f, 0.32f);
    static readonly Color IdleRing = new Color(1f, 0.62f, 0.62f);
    static readonly Color PressedPad = new Color(0.25f, 0.82f, 0.42f);
    static readonly Color PressedRing = new Color(0.65f, 1f, 0.72f);

    public Vector2Int Cell { get; private set; }
    public bool IsPressed { get; private set; }

    Transform top;
    Renderer pad, ring;
    Light glow;

    public void Init(Vector2Int cell, Transform topGroup, Renderer padRenderer, Renderer ringRenderer, Light glowLight)
    {
        Cell = cell;
        top = topGroup;
        pad = padRenderer;
        ring = ringRenderer;
        glow = glowLight;
        Apply();
    }

    public void SetPressed(bool pressed)
    {
        if (pressed == IsPressed) return;
        IsPressed = pressed;
        Apply();
    }

    void Apply()
    {
        pad.sharedMaterial = MaterialCache.Get(IsPressed ? PressedPad : IdlePad, 0.5f);
        ring.sharedMaterial = MaterialCache.Get(IsPressed ? PressedRing : IdleRing, 0.6f);
        top.localPosition = new Vector3(0f, IsPressed ? -0.02f : 0f, 0f);
        if (glow != null) glow.color = IsPressed ? PressedPad : IdlePad;
    }
}
