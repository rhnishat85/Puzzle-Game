using UnityEngine;

// Spinning key. Touch it to pick it up.
public class KeyPickup : MonoBehaviour
{
    Vector3 basePosition;

    void Start()
    {
        basePosition = transform.position;
    }

    void Update()
    {
        transform.Rotate(0f, 150f * Time.deltaTime, 0f, Space.World);
        transform.position = basePosition + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.08f;

        var lm = LevelManager.Instance;
        if (lm != null && LevelManager.CanControl && lm.PlayerWithin(basePosition, 0.55f))
        {
            lm.AddKey();
            Destroy(gameObject);
        }
    }
}
