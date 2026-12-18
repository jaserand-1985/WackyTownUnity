using UnityEngine;

// Sways the cloud layer slowly from side to side, so the sky reads as moving.
public class WackyCloudDrift : MonoBehaviour
{
    public float amplitude = 30f;   // metres either side of the start position
    public float period = 120f;     // seconds for one full sway

    Vector3 start;

    void Start()
    {
        start = transform.localPosition;
    }

    void Update()
    {
        float s = Mathf.Sin(Time.time * 2f * Mathf.PI / period);
        transform.localPosition = start + new Vector3(s * amplitude, 0f, 0f);
    }
}
