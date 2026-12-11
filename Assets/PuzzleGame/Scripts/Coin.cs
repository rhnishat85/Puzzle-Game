using UnityEngine;

// Spinning coin. Optional bonus, shown on the score screen.
public class Coin : MonoBehaviour
{
    Vector3 basePosition;

    void Start()
    {
        basePosition = transform.position;
    }

    void Update()
    {
        transform.Rotate(0f, 200f * Time.deltaTime, 0f, Space.World);
        transform.position = basePosition + Vector3.up * Mathf.Sin(Time.time * 4f + basePosition.x) * 0.06f;

        var lm = LevelManager.Instance;
        if (lm != null && LevelManager.CanControl && lm.PlayerWithin(basePosition, 0.5f))
        {
            lm.CollectCoin();
            Destroy(gameObject);
        }
    }
}
