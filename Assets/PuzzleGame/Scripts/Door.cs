using UnityEngine;

// Plate door: opens when every plate has a crate.
// Locked door: opens when the player walks into it while holding a key.
public class Door : MonoBehaviour
{
    public enum DoorType { Plate, Locked }

    public DoorType Type { get; private set; }
    public Vector2Int Cell { get; private set; }
    public bool IsOpen { get; private set; }

    Vector3 closedPosition;
    Collider col;
    float messageCooldown;

    public void Init(DoorType type, Vector2Int cell)
    {
        Type = type;
        Cell = cell;
        closedPosition = transform.position;
        col = GetComponent<Collider>();
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        if (col != null) col.enabled = false;
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (col != null) col.enabled = true;
    }

    void Update()
    {
        Vector3 target = IsOpen ? closedPosition + Vector3.down * 1.25f : closedPosition;
        transform.position = Vector3.MoveTowards(transform.position, target, 4f * Time.deltaTime);

        if (Type != DoorType.Locked || IsOpen) return;

        messageCooldown -= Time.deltaTime;
        var lm = LevelManager.Instance;
        if (lm == null || !LevelManager.CanControl) return;

        if (lm.PlayerWithin(closedPosition, 0.95f))
        {
            if (lm.UseKey())
            {
                Open();
                lm.Flash("Door unlocked!");
            }
            else if (messageCooldown <= 0f)
            {
                lm.Flash("Locked! You need a key.");
                messageCooldown = 2f;
            }
        }
    }
}
