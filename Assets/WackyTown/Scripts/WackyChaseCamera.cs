using UnityEngine;

// Follows the car. On the normal road it sits behind and above the car, on the car's own axes, with the up
// direction leaning toward world up. On the loop it switches to a fixed side-on view from outside the ring,
// because a chase camera there would sit inside the road band.
public class WackyChaseCamera : MonoBehaviour
{
    public float distance = 7.5f;   // metres behind the car
    public float height = 2.6f;     // metres above the car
    public float lookAhead = 8f;    // metres ahead of the car to look at
    public float smoothTime = 0.10f;

    // Centre of the loop, from the road pieces: x 15.2 to 43.2, y 0 to 28. The loop drifts sideways from z 70
    // to z 85 over one turn, so its middle sits at z 77.5.
    static readonly Vector3 LoopCentre = new Vector3(29.21f, 14f, 77.5f);

    Transform target;
    Vector3 velocity;
    bool first = true;

    void Start()
    {
        var car = GameObject.Find("WackyTown/Car");
        if (car != null) target = car.transform;
        else Debug.LogError("WackyChaseCamera: WackyTown/Car not found.");
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 p = target.position;
        // The loop view covers the steep approach and exit too, where a chase camera would sit under the road.
        bool onLoop = p.x > 3f && p.x < 60f && p.z > 56f && p.z < 92f;

        Vector3 want;
        Vector3 focus;
        Vector3 upDir;
        if (onLoop)
        {
            want = LoopCentre + new Vector3(0f, 0f, -30f);
            focus = Vector3.Lerp(LoopCentre, p, 0.5f);
            upDir = Vector3.up;
        }
        else
        {
            // Lerp, not Slerp: a slerp between opposite vectors (car upside down) is undefined.
            upDir = Vector3.Lerp(target.up, Vector3.up, 0.8f).normalized;
            want = p - target.forward * distance + upDir * height;
            focus = p + target.forward * lookAhead + upDir * 1f;
        }

        // Snap on the first frame, and when the view jumps (a view switch, or the car wrapping to the start).
        if (first || (want - transform.position).sqrMagnitude > 400f)
        {
            transform.position = want;
            velocity = Vector3.zero;
            first = false;
        }
        else
        {
            transform.position = Vector3.SmoothDamp(transform.position, want, ref velocity, smoothTime);
        }

        Vector3 dir = focus - transform.position;
        if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir, upDir);
    }
}
