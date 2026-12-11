using UnityEngine;

// Isometric camera (orthographic). Keeps the whole level in view and leans a little toward the player.
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public float pitch = 48f;
    public float yaw = 35f;
    [Range(0f, 1f)] public float followAmount = 0.2f;
    public float smoothTime = 0.35f;
    public float margin = 1.2f;

    Camera cam;
    Vector3 levelCenter;
    Vector2 levelSize = new Vector2(10, 10);
    Transform target;
    Vector3 velocity;
    float sizeVelocity;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
    }

    public void Setup(Vector3 center, Vector2 size, Transform followTarget, bool snap)
    {
        levelCenter = center;
        levelSize = size;
        target = followTarget;
        if (snap)
        {
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.position = DesiredPosition();
            cam.orthographicSize = DesiredSize();
            velocity = Vector3.zero;
            sizeVelocity = 0f;
        }
    }

    void LateUpdate()
    {
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        transform.position = Vector3.SmoothDamp(transform.position, DesiredPosition(), ref velocity, smoothTime);
        cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, DesiredSize(), ref sizeVelocity, smoothTime);
    }

    Vector3 DesiredPosition()
    {
        Vector3 look = levelCenter;
        if (target != null)
        {
            Vector3 p = new Vector3(target.position.x, 0f, target.position.z);
            look = Vector3.Lerp(levelCenter, p, followAmount);
        }
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        // Nudge the view up a bit so the HUD at the top doesn't cover the level.
        look += rot * Vector3.up * 0.6f;
        return look - rot * Vector3.forward * 30f;
    }

    // Projects the level corners onto the screen to find how big the view must be.
    float DesiredSize()
    {
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 right = rot * Vector3.right;
        Vector3 up = rot * Vector3.up;
        float hx = levelSize.x * 0.5f, hz = levelSize.y * 0.5f;
        float maxR = 0f, maxU = 0f;

        for (int ix = -1; ix <= 1; ix += 2)
            for (int iz = -1; iz <= 1; iz += 2)
                for (int iy = 0; iy <= 1; iy++)
                {
                    Vector3 corner = new Vector3(ix * hx, iy * 1.5f, iz * hz);
                    maxR = Mathf.Max(maxR, Mathf.Abs(Vector3.Dot(corner, right)));
                    maxU = Mathf.Max(maxU, Mathf.Abs(Vector3.Dot(corner, up)));
                }

        float aspect = cam.aspect > 0.01f ? cam.aspect : 16f / 9f;
        return Mathf.Max(maxU, maxR / aspect) + margin;
    }
}
