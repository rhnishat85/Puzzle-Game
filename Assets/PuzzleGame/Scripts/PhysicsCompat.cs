using UnityEngine;

// Unity 6 e Rigidbody.velocity -> linearVelocity, drag -> linearDamping hoyeche.
// Ei helper duita version-ei kaj kore.
public static class PhysicsCompat
{
    public static void SetVelocity(Rigidbody rb, Vector3 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }

    public static void SetDamping(Rigidbody rb, float d)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearDamping = d;
#else
        rb.drag = d;
#endif
    }
}
