using UnityEngine;

/// <summary>
/// A 3D hand with skin, knuckles and fingernails that follows one tracked hand:
/// rounded finger segments between the joints, a solid palm and nails on the fingertips.
/// </summary>
public class HandVisual : MonoBehaviour
{
    [System.NonSerialized] public HandTracking.Hand hand;
    public Color skin = new Color(0.87f, 0.66f, 0.53f);

    // Finger segments: joint pairs, with a radius for each.
    static readonly int[,] Bones =
    {
        { 1, 2 }, { 2, 3 }, { 3, 4 },          // thumb
        { 5, 6 }, { 6, 7 }, { 7, 8 },          // index
        { 9, 10 }, { 10, 11 }, { 11, 12 },     // middle
        { 13, 14 }, { 14, 15 }, { 15, 16 },    // ring
        { 17, 18 }, { 18, 19 }, { 19, 20 },    // little finger
        { 0, 1 },                              // thumb base
    };
    static readonly float[] Radius =
    {
        0.0115f, 0.0105f, 0.0095f,
        0.0098f, 0.0088f, 0.0080f,
        0.0100f, 0.0091f, 0.0082f,
        0.0094f, 0.0086f, 0.0078f,
        0.0084f, 0.0076f, 0.0070f,
        0.0150f,
    };
    static readonly int[] Tips = { 4, 8, 12, 16, 20 };

    Transform[] segs;
    Transform[] nails;
    Mesh palm;
    readonly Vector3[] pv = new Vector3[14];
    Renderer[] rends;
    bool shown = true;

    void Start()
    {
        var skinMat = RoomMaterials.Lit(skin, 0.35f);
        var nailMat = RoomMaterials.Lit(new Color(0.96f, 0.8f, 0.76f), 0.75f);
        segs = new Transform[Bones.GetLength(0)];
        for (int i = 0; i < segs.Length; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "Finger " + i;
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = skinMat;
            go.transform.SetParent(transform, false);
            segs[i] = go.transform;
        }
        nails = new Transform[5];
        for (int i = 0; i < 5; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Nail " + i;
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = nailMat;
            go.transform.SetParent(transform, false);
            nails[i] = go.transform;
        }
        var palmGo = new GameObject("Palm");
        palmGo.transform.SetParent(transform, false);
        palm = new Mesh { name = "Palm" };
        palm.MarkDynamic();
        palmGo.AddComponent<MeshFilter>().sharedMesh = palm;
        palmGo.AddComponent<MeshRenderer>().sharedMaterial = skinMat;
        rends = GetComponentsInChildren<Renderer>();
        foreach (var r in rends) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void LateUpdate()
    {
        bool show = hand != null && hand.visible;
        if (show != shown)
        {
            shown = show;
            foreach (var r in rends) r.enabled = show;
        }
        if (!show) return;
        var j = hand.joints;

        for (int i = 0; i < segs.Length; i++)
        {
            Vector3 a = j[Bones[i, 0]], b = j[Bones[i, 1]];
            Vector3 d = b - a;
            float len = d.magnitude, r = Radius[i];
            var t = segs[i];
            t.position = (a + b) * 0.5f;
            if (len > 0.0001f) t.rotation = Quaternion.FromToRotation(Vector3.up, d / len);
            // Unity's capsule is 2 m tall and 1 m wide.
            t.localScale = new Vector3(r * 2f, (len + r * 2f) * 0.5f, r * 2f);
        }

        // Nails sit on the back of each fingertip.
        Vector3 back = -hand.palmNormal;
        for (int i = 0; i < 5; i++)
        {
            Vector3 tip = j[Tips[i]], prev = j[Tips[i] - 1];
            Vector3 dir = (tip - prev).normalized;
            float r = Radius[i * 3 + 2];
            Vector3 side = Vector3.Cross(dir, back).normalized;
            Vector3 up = Vector3.Cross(side, dir).normalized;
            var n = nails[i];
            n.position = tip - dir * r * 0.6f + up * r * 0.72f;
            n.rotation = Quaternion.LookRotation(dir, up);
            n.localScale = new Vector3(r * 1.5f, r * 0.35f, r * 1.9f);
        }

        UpdatePalm(j, back);
    }

    // A thick palm: the outline wrist → thumb base → knuckles, copied to the front and back of the hand.
    void UpdatePalm(Vector3[] j, Vector3 back)
    {
        int[] ring = { 0, 1, 2, 5, 9, 13, 17 };
        const float thick = 0.011f;
        Vector3 c = Vector3.zero;
        foreach (int k in ring) c += j[k];
        c /= ring.Length;
        for (int i = 0; i < ring.Length; i++)
        {
            Vector3 p = j[ring[i]];
            p += (p - c).normalized * 0.004f;              // a little wider than the joints
            pv[i] = p + back * thick;
            pv[i + ring.Length] = p - back * thick;
        }
        int n = ring.Length;
        var tri = new System.Collections.Generic.List<int>(n * 12);
        for (int i = 1; i < n - 1; i++)
        {
            tri.Add(0); tri.Add(i); tri.Add(i + 1);                 // back face
            tri.Add(n); tri.Add(n + i + 1); tri.Add(n + i);         // palm face
        }
        for (int i = 0; i < n; i++)
        {
            int a = i, b = (i + 1) % n;
            tri.Add(a); tri.Add(b + n); tri.Add(b);
            tri.Add(a); tri.Add(a + n); tri.Add(b + n);
        }
        palm.Clear();
        palm.vertices = pv;
        palm.SetTriangles(tri, 0);
        palm.RecalculateNormals();
        palm.RecalculateBounds();
        // Faces may point either way depending on the hand, so make the palm double-sided by duplicating it reversed.
        var t2 = new int[tri.Count * 2];
        tri.CopyTo(t2);
        for (int i = 0; i < tri.Count; i += 3) { t2[tri.Count + i] = tri[i]; t2[tri.Count + i + 1] = tri[i + 2]; t2[tri.Count + i + 2] = tri[i + 1]; }
        palm.triangles = t2;
    }
}
