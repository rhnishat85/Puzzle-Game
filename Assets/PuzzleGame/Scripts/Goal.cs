using UnityEngine;

// The exit arch. Walk into the glowing portal to finish the level.
public class Goal : MonoBehaviour
{
    Transform glow;
    Vector3 glowScale;

    public void Init(Transform glowTransform)
    {
        glow = glowTransform;
        glowScale = glow.localScale;
    }

    void Update()
    {
        if (glow != null)
        {
            float pulse = 1f + Mathf.Sin(Time.time * 3f) * 0.05f;
            glow.localScale = new Vector3(glowScale.x * pulse, glowScale.y, glowScale.z);
        }

        var lm = LevelManager.Instance;
        if (lm != null && LevelManager.CanControl && lm.PlayerWithin(transform.position, 0.45f))
            lm.CompleteLevel();
    }
}
