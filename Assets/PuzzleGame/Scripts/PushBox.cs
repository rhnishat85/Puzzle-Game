using UnityEngine;

// A crate. It always slides exactly one tile, so it lines up with plates and corridors.
[RequireComponent(typeof(Rigidbody))]
public class PushBox : MonoBehaviour
{
    public float slideTime = 0.18f;

    public Vector2Int Cell { get; private set; }
    public bool IsMoving { get; private set; }

    Rigidbody rb;
    Vector3 from, to;
    float t;

    public void Init(Vector2Int cell)
    {
        Cell = cell;
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    public bool TryPush(Vector2Int direction)
    {
        if (IsMoving || LevelManager.Instance == null) return false;

        Vector2Int target = Cell + direction;
        if (LevelManager.Instance.IsBlockedForBox(target)) return false;

        from = transform.position;
        to = LevelManager.CellToWorld(target, from.y);
        Cell = target;
        t = 0f;
        IsMoving = true;
        LevelManager.Instance.CountPush();
        return true;
    }

    void FixedUpdate()
    {
        if (!IsMoving) return;

        t += Time.fixedDeltaTime / slideTime;
        if (t >= 1f)
        {
            rb.MovePosition(to);
            IsMoving = false;
        }
        else
        {
            rb.MovePosition(Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)));
        }
    }
}
