using UnityEngine;

// Step in to warp to the linked portal.
public class Portal : MonoBehaviour
{
    public Portal Partner { get; set; }

    Transform swirl;
    bool waitForExit;

    public void Init(Transform swirlTransform)
    {
        swirl = swirlTransform;
    }

    void Update()
    {
        if (swirl != null) swirl.Rotate(0f, 220f * Time.deltaTime, 0f, Space.World);

        var lm = LevelManager.Instance;
        if (lm == null || Partner == null || !LevelManager.CanControl) return;

        if (waitForExit)
        {
            if (!lm.PlayerWithin(transform.position, 0.65f)) waitForExit = false;
            return;
        }

        if (lm.PlayerWithin(transform.position, 0.35f))
        {
            Partner.waitForExit = true;
            lm.Player.TeleportTo(Partner.transform.position);
            lm.Flash("Whoosh!");
        }
    }
}
