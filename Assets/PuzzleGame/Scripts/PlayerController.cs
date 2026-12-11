using UnityEngine;

// The player: moves with WASD / Arrow keys and pushes crates one tile at a time.
[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 4.5f;
    [Tooltip("How long you must push against a crate before it moves.")]
    public float pushDelay = 0.12f;

    Rigidbody rb;
    Transform visual, footL, footR, armL, armR;
    Vector3 footLBase, footRBase;
    Vector3 moveInput;
    Vector3 facing = Vector3.back;
    float pushTimer;
    float animTime;
    bool celebrating;

    public bool IsDead { get; private set; }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.sleepThreshold = 0f;
    }

    public void Init(Transform visualRoot, Transform leftFoot, Transform rightFoot, Transform leftArm, Transform rightArm)
    {
        visual = visualRoot;
        footL = leftFoot;
        footR = rightFoot;
        armL = leftArm;
        armR = rightArm;
        footLBase = footL.localPosition;
        footRBase = footR.localPosition;
    }

    void Update()
    {
        if (visual == null) return;

        if (IsDead)
        {
            moveInput = Vector3.zero;
            visual.localScale = Vector3.MoveTowards(visual.localScale, Vector3.zero, 2.5f * Time.deltaTime);
            visual.Rotate(0f, 720f * Time.deltaTime, 0f, Space.World);
            return;
        }

        if (celebrating)
        {
            moveInput = Vector3.zero;
            animTime += Time.deltaTime;
            visual.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(animTime * 6f)) * 0.45f, 0f);
            visual.rotation = Quaternion.Slerp(visual.rotation, Quaternion.LookRotation(Vector3.back), 8f * Time.deltaTime);
            float wave = Mathf.Sin(animTime * 12f) * 15f;
            armL.localRotation = Quaternion.Euler(0f, 0f, -150f + wave);
            armR.localRotation = Quaternion.Euler(0f, 0f, 150f - wave);
            return;
        }

        if (LevelManager.CanControl)
        {
            Vector2 m = PuzzleInput.GetMove();
            moveInput = new Vector3(m.x, 0f, m.y);
            if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();
        }
        else
        {
            moveInput = Vector3.zero;
        }

        bool moving = moveInput.sqrMagnitude > 0.01f;
        if (moving) facing = moveInput.normalized;
        visual.rotation = Quaternion.Slerp(visual.rotation, Quaternion.LookRotation(facing), 12f * Time.deltaTime);

        if (moving)
        {
            animTime += Time.deltaTime * 14f;
            float step = Mathf.Sin(animTime);
            visual.localPosition = new Vector3(0f, Mathf.Abs(step) * 0.08f, 0f);
            footL.localPosition = footLBase + new Vector3(0f, Mathf.Max(0f, step) * 0.08f, step * 0.12f);
            footR.localPosition = footRBase + new Vector3(0f, Mathf.Max(0f, -step) * 0.08f, -step * 0.12f);
            armL.localRotation = Quaternion.Euler(-step * 35f, 0f, -10f);
            armR.localRotation = Quaternion.Euler(step * 35f, 0f, 10f);
        }
        else
        {
            float k = 10f * Time.deltaTime;
            visual.localPosition = Vector3.Lerp(visual.localPosition, Vector3.zero, k);
            footL.localPosition = Vector3.Lerp(footL.localPosition, footLBase, k);
            footR.localPosition = Vector3.Lerp(footR.localPosition, footRBase, k);
            armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(0f, 0f, -10f), k);
            armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(0f, 0f, 10f), k);
        }
    }

    void FixedUpdate()
    {
        if (IsDead || celebrating)
        {
            PhysicsCompat.SetVelocity(rb, Vector3.zero);
            return;
        }

        PhysicsCompat.SetVelocity(rb, moveInput * moveSpeed);
        HandlePush();
    }

    void HandlePush()
    {
        if (moveInput.sqrMagnitude < 0.25f)
        {
            pushTimer = 0f;
            return;
        }

        // Push only straight: up, down, left or right.
        Vector3 dir = Mathf.Abs(moveInput.x) >= Mathf.Abs(moveInput.z)
            ? new Vector3(Mathf.Sign(moveInput.x), 0f, 0f)
            : new Vector3(0f, 0f, Mathf.Sign(moveInput.z));

        RaycastHit hit;
        if (Physics.Raycast(rb.position, dir, out hit, 0.65f, ~0, QueryTriggerInteraction.Ignore))
        {
            var box = hit.collider.GetComponentInParent<PushBox>();
            if (box != null && !box.IsMoving)
            {
                pushTimer += Time.fixedDeltaTime;
                if (pushTimer >= pushDelay)
                {
                    pushTimer = 0f;
                    box.TryPush(new Vector2Int(Mathf.RoundToInt(dir.x), -Mathf.RoundToInt(dir.z)));
                }
                return;
            }
        }
        pushTimer = 0f;
    }

    public void TeleportTo(Vector3 position)
    {
        position.y = transform.position.y;
        PhysicsCompat.SetVelocity(rb, Vector3.zero);
        rb.position = position;
        transform.position = position;
    }

    public void Die()
    {
        IsDead = true;
    }

    public void Celebrate()
    {
        celebrating = true;
        animTime = 0f;
    }
}
