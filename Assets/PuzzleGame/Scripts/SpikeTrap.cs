using UnityEngine;

// Spikes that pop up on a timer. They poke out a little first as a warning.
public class SpikeTrap : MonoBehaviour
{
    const float Period = 2.6f;
    const float DownTime = 1.4f;
    const float WarnTime = 0.4f;

    Transform spikes;
    float phase;
    float timer;

    public void Init(Transform spikeGroup, float phaseOffset)
    {
        spikes = spikeGroup;
        phase = phaseOffset;
    }

    void Update()
    {
        timer += Time.deltaTime;
        float t = Mathf.Repeat(timer + phase, Period);

        float targetY = t < DownTime ? -0.3f : (t < DownTime + WarnTime ? -0.15f : 0.25f);
        float speed = targetY > spikes.localPosition.y ? 8f : 3f;
        spikes.localPosition = new Vector3(0f, Mathf.MoveTowards(spikes.localPosition.y, targetY, speed * Time.deltaTime), 0f);

        bool dangerous = spikes.localPosition.y > 0f;
        var lm = LevelManager.Instance;
        if (dangerous && lm != null && LevelManager.CanControl && lm.PlayerWithin(transform.position, 0.6f))
            lm.KillPlayer("Ouch, spikes!");
    }
}
