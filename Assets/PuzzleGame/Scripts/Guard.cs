using UnityEngine;

// A red guard that walks back and forth. Touching it sends you back to the start.
public class Guard : MonoBehaviour
{
    Vector3 pointA, pointB;
    float speed, distance, t, direction = 1f;
    Transform visual;

    public void Init(Vector3 a, Vector3 b, Vector3 start, float moveSpeed, Transform visualRoot)
    {
        pointA = a;
        pointB = b;
        speed = moveSpeed;
        visual = visualRoot;
        distance = Vector3.Distance(a, b);
        t = distance > 0.01f ? Vector3.Distance(a, start) / distance : 0f;
    }

    void Update()
    {
        if (distance > 0.01f)
        {
            t += direction * speed * Time.deltaTime / distance;
            if (t >= 1f) { t = 1f; direction = -1f; }
            else if (t <= 0f) { t = 0f; direction = 1f; }
            transform.position = Vector3.Lerp(pointA, pointB, t);

            Vector3 face = (pointB - pointA).normalized * direction;
            visual.rotation = Quaternion.Slerp(visual.rotation, Quaternion.LookRotation(face), 10f * Time.deltaTime);
        }
        visual.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * 8f)) * 0.06f, 0f);

        var lm = LevelManager.Instance;
        if (lm != null && LevelManager.CanControl && lm.PlayerWithin(transform.position, 0.7f))
            lm.KillPlayer("A guard caught you!");
    }
}
