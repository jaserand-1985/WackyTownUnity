using System.Collections.Generic;
using UnityEngine;

// Drives the car along the road: RoadPiece_000..127, then RoadExt_000..049, in order.
// The car sits on its wheels: the front and rear wheel points are on the road, and the car faces the line between
// them, so it banks in the turns and its nose and tail follow the loop.
// When it reaches the end of the road it wraps back to the start. Two exhaust puffs come from the tailpipes.
public class WackyDrive : MonoBehaviour
{
    public float speed = 14f;          // metres per second
    public float wheelRadius = 0.36f;  // matches the tyre in the car builder

    Vector3[] pos;
    Quaternion[] rot;
    float[] cum;                       // distance along the road at each point
    float total;
    float dist;
    public float bodyLift = 0.20f;     // metres the car's body is raised above the wheels, so the nose and tail clear the road
    Transform[] wheels;
    float frontZ = 4.35f;              // front and rear axles, metres from the car's origin (measured from the wheels in Start)
    float rearZ = 1.25f;
    const float roadTop = 0.2f;        // the road surface is half a road piece (0.4 m thick) above the path
    const float tyreBottom = 0.09f;    // the tyres' lowest point, above the car's origin

    void Start()
    {
        BuildPath();
        wheels = new Transform[]
        {
            transform.Find("WheelPivot_FL"), transform.Find("WheelPivot_FR"),
            transform.Find("WheelPivot_RL"), transform.Find("WheelPivot_RR")
        };
        if (wheels[0] != null && wheels[1] != null && wheels[2] != null && wheels[3] != null)
        {
            frontZ = 0.5f * (wheels[0].localPosition.z + wheels[1].localPosition.z);
            rearZ = 0.5f * (wheels[2].localPosition.z + wheels[3].localPosition.z);
        }
        // Raise the car's own parts above the wheels, so the nose and tail clear the road in the loop.
        foreach (Transform child in transform)
        {
            if (child.name.StartsWith("Car")) child.localPosition += Vector3.up * bodyLift;
        }
        Material smokeMat = MakeSmokeMaterial(MakeDiscTexture());
        MakeExhaust(new Vector3(-0.5f, 0.36f, 0.2f), smokeMat);
        MakeExhaust(new Vector3(0.5f, 0.36f, 0.2f), smokeMat);
    }

    void BuildPath()
    {
        var road = GameObject.Find("WackyTown/Road");
        if (road == null)
        {
            Debug.LogError("WackyDrive: WackyTown/Road not found.");
            enabled = false;
            return;
        }
        var rt = road.transform;
        var list = new List<Transform>();
        for (int i = 0; i < 200; i++)
        {
            var t = rt.Find("RoadPiece_" + i.ToString("000"));
            if (t == null) break;
            list.Add(t);
        }
        for (int i = 0; i < 200; i++)
        {
            var t = rt.Find("RoadExt_" + i.ToString("000"));
            if (t == null) break;
            list.Add(t);
        }
        int n = list.Count;
        pos = new Vector3[n];
        rot = new Quaternion[n];
        cum = new float[n];
        for (int i = 0; i < n; i++)
        {
            pos[i] = list[i].position;
            rot[i] = list[i].rotation;
            if (i > 0) cum[i] = cum[i - 1] + Vector3.Distance(pos[i - 1], pos[i]);
        }
        total = cum[n - 1];
        dist = 0f;
    }

    void Update()
    {
        if (pos == null || pos.Length < 2) return;

        float step = speed * Time.deltaTime;
        dist += step;
        if (dist >= total) dist -= total;

        PlaceOnWheels();

        // Spin the wheels by the distance rolled. Positive rotation about x rolls the car forward.
        float deg = step / wheelRadius * Mathf.Rad2Deg;
        foreach (var w in wheels)
        {
            if (w != null) w.Rotate(Vector3.right, deg, Space.Self);
        }
    }

    // Point on the road surface a distance along the path (wrapping at the end), and the road's up direction there.
    void RoadAt(float s, out Vector3 p, out Vector3 up)
    {
        s = Mathf.Repeat(s, total);
        int i = 0;
        while (i < pos.Length - 2 && cum[i + 1] <= s) i++;
        float seg = cum[i + 1] - cum[i];
        float t = seg > 0f ? (s - cum[i]) / seg : 0f;
        up = (Quaternion.Slerp(rot[i], rot[i + 1], t) * Vector3.up).normalized;
        p = Vector3.Lerp(pos[i], pos[i + 1], t) + up * roadTop;
    }

    // Puts the car on its wheels. The front and rear wheels sit on the road at their own distances along the path;
    // the car faces the line between those two points, and its middle is on that line. Near the wrap back to the
    // start the two points are at opposite ends of the road, so the plain path pose is used for those frames.
    void PlaceOnWheels()
    {
        float wheelSpan = frontZ - rearZ;
        Vector3 pf, uf, pr, ur;
        RoadAt(dist + frontZ, out pf, out uf);
        RoadAt(dist + rearZ, out pr, out ur);
        float chord = Vector3.Distance(pf, pr);
        if (chord > 0.8f * wheelSpan && chord < 1.2f * wheelSpan)
        {
            Vector3 up = (uf + ur).normalized;
            Vector3 forward = Vector3.ProjectOnPlane(pf - pr, up).normalized;
            Vector3 middle = 0.5f * (pf + pr);
            transform.SetPositionAndRotation(middle - up * tyreBottom - forward * (0.5f * (frontZ + rearZ)), Quaternion.LookRotation(forward, up));
            return;
        }
        int i = 0;
        while (i < pos.Length - 2 && cum[i + 1] <= dist) i++;
        float seg = cum[i + 1] - cum[i];
        float t = seg > 0f ? (dist - cum[i]) / seg : 0f;
        transform.SetPositionAndRotation(
            Vector3.Lerp(pos[i], pos[i + 1], t),
            Quaternion.Slerp(rot[i], rot[i + 1], t));
    }

    void MakeExhaust(Vector3 localPos, Material mat)
    {
        var go = new GameObject("Exhaust");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(-55f, 0f, 0f); // emitter +Y points back and up

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // a new system starts playing; stop it before configuring
        var psr = go.GetComponent<ParticleSystemRenderer>();
        if (psr == null) psr = go.AddComponent<ParticleSystemRenderer>();
        psr.renderMode = ParticleSystemRenderMode.Billboard;
        psr.alignment = ParticleSystemRenderSpace.View;
        psr.sharedMaterial = mat;

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.maxParticles = 200;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.22f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.80f, 0.80f, 0.82f, 0.55f));
        main.gravityModifier = -0.02f;

        var emission = ps.emission;
        emission.rateOverTime = 16f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 9f;
        shape.radius = 0.05f;

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 2.2f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(g);

        ps.Play();
    }

    // Soft round puff, alpha falling off to the edge.
    static Texture2D MakeDiscTexture()
    {
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f;
                float dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r);
                a = a * a * (3f - 2f * a);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    static Material MakeSmokeMaterial(Texture2D tex)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        return m;
    }
}
