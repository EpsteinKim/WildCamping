using UnityEngine;
using UnityEngine.InputSystem;
using Cursor = UnityEngine.Cursor;

/// The photos as prints in the hand, newest on top. Left button or the right arrow key leafs on, right button or the left arrow key back.
public class Prints : MonoBehaviour
{
    public Material paper, picture;

    public event System.Action Leafed;
    public bool InHand { get; private set; }

    const float Wide = 0.168f, Tall = 0.118f, Border = 0.007f, Slide = 0.42f, Lift = 0.5f;
    static readonly Vector3 Held = new(0, -0.004f, 0.195f), Below = new(0.05f, -0.26f, -0.02f), Aside = new(0.42f, -0.07f, -0.015f);
    static readonly int Map = Shader.PropertyToID("_BaseColorMap"), Glow = Shader.PropertyToID("_EmissiveColorMap");

    class Sheet { public Transform body; public Renderer face; public Texture2D photo; public float tilt; }

    Sheet top, under;
    Transform hand, grasp; // grasp: where the right hand is, which draws the top one aside
    HandHold[] holds;
    Camper camper;
    int at;
    int way; // +1: the top one is on its way out; -1: one is coming back in
    float slide, lift;
    MaterialPropertyBlock block;

    void Build()
    {
        block = new MaterialPropertyBlock();
        hand = new GameObject("Prints").transform;
        hand.SetParent(GetComponentInChildren<Camera>().transform, false);
        Mesh back = Curved(Wide, Tall, 0), front = Curved(Wide - Border * 2, Tall - Border * 2, 0.0003f);
        Sheet Make(float tilt)
        {
            var s = new Sheet { tilt = tilt, body = new GameObject("Print").transform };
            s.body.SetParent(hand, false);
            Part(s.body, back, paper);
            s.face = Part(s.body, front, picture);
            return s;
        }
        (top, under) = (Make(-1.2f), Make(2.1f));
        Transform Turned(string name, Transform on)
        {
            var t = new GameObject(name).transform;
            t.SetParent(on, false);
            t.SetLocalPositionAndRotation(new Vector3(0, 0, 0.009f), Quaternion.LookRotation(Vector3.down, Vector3.back)); // as HandHold.Leaf wants a sheet to lie, at the edges, which are bowed back
            return t;
        }
        grasp = new GameObject("Grasp").transform;
        grasp.SetParent(hand, false);
        holds = new[] { HandHold.Leaf(Turned("Left", hand), -1, Wide / 2, Tall / 2), HandHold.Leaf(Turned("Right", grasp), 1, Wide / 2, Tall / 2) };
        camper = GetComponent<Camper>();
    }

    static Renderer Part(Transform parent, Mesh mesh, Material look)
    {
        var go = new GameObject("part", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = look;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }

    /// A sheet facing -z, bowed a little as paper held by its edges is.
    static Mesh Curved(float wide, float tall, float near)
    {
        const int n = 12;
        var points = new Vector3[(n + 1) * 2];
        var uvs = new Vector2[points.Length];
        var tris = new int[n * 6];
        for (int i = 0, t = 0; i <= n; i++)
        {
            float u = i / (float)n, x = (u - 0.5f) * wide;
            for (int j = 0; j < 2; j++)
            {
                points[i * 2 + j] = new Vector3(x, (j - 0.5f) * tall, x * x * 0.9f - near);
                uvs[i * 2 + j] = new Vector2(u, j);
            }
            if (i == n) break;
            int a = i * 2;
            tris[t++] = a; tris[t++] = a + 1; tris[t++] = a + 2; tris[t++] = a + 2; tris[t++] = a + 1; tris[t++] = a + 3;
        }
        var mesh = new Mesh { name = "Print", vertices = points, uv = uvs, triangles = tris };
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        return mesh;
    }

    public void Take()
    {
        if (!hand) Build();
        hand.gameObject.SetActive(true);
        InHand = true;
        if (camper) (camper.Reading[0], camper.Reading[1]) = (holds[0], holds[1]);
        (at, way, slide, lift) = (Photos.All.Count - 1, 0, 0, 0);
        Put(top, at);
        Put(under, at - 1);
        if (Hint.First(Photos.All.Count > 1 ? "leaf" : "prints")) Hint.Say(Photos.All.Count > 1 ? "왼쪽 / 오른쪽 버튼으로 넘기고, P로 넣습니다" : "P로 넣습니다");
    }

    public void PutAway()
    {
        if (!InHand) return;
        InHand = false;
        if (camper) camper.Reading[0] = camper.Reading[1] = null;
        hand.gameObject.SetActive(false);
        Put(top, -1);
        Put(under, -1);
    }

    /// Shows photo `index` on this sheet; the sheet is gone when there is no such photo.
    void Put(Sheet s, int index)
    {
        if (s.photo) Destroy(s.photo);
        s.photo = null;
        bool there = index >= 0 && index < Photos.All.Count;
        s.body.gameObject.SetActive(there);
        if (!there) return;
        s.photo = Photos.Load(Photos.All[index]);
        var shown = s.photo ? s.photo : Texture2D.grayTexture;
        block.SetTexture(Map, shown);
        block.SetTexture(Glow, shown);
        s.face.SetPropertyBlock(block);
    }

    void OnDestroy() { if (top != null) { Destroy(top.photo); Destroy(under.photo); } }

    void LateUpdate()
    {
        if (!InHand || Time.timeScale == 0) return;
        if (way == 0 && lift > 0.5f && Cursor.lockState == CursorLockMode.Locked)
        {
            float wheel = Controls.Step;
            if ((Controls.LeftPressed || Controls.Pressed(Key.RightArrow) || wheel < 0) && at > 0) (way, slide) = (1, 0);
            else if ((Controls.RightPressed || Controls.Pressed(Key.LeftArrow) || wheel > 0) && at < Photos.All.Count - 1)
            {
                (way, slide) = (-1, 1);
                Put(under, ++at);
                (top, under) = (under, top);
            }
            if (way != 0) Leafed?.Invoke();
        }
        if (way != 0)
        {
            slide = Mathf.Clamp01(slide + way * Time.deltaTime / Slide);
            if (way == 1 && slide == 1)
            {
                Put(top, --at - 1);
                (top, under) = (under, top);
                (way, slide) = (0, 0);
            }
            else if (way == -1 && slide == 0) way = 0;
        }

        lift = Mathf.Min(1, lift + Time.deltaTime / Lift);
        float k = Mathf.SmoothStep(0, 1, lift), t = Time.time, sway = Settings.HeadMovement;
        hand.SetLocalPositionAndRotation(
            Vector3.Lerp(Below, Held + new Vector3(Mathf.Sin(t * 0.9f), Mathf.Sin(t * 1.4f + 1)) * (0.0012f * sway), k),
            Quaternion.Slerp(Quaternion.Euler(50, 0, 6), Quaternion.Euler(4 + Mathf.Sin(t * 1.1f) * 0.6f * sway, 0, Mathf.Sin(t * 0.7f) * 0.5f * sway), k));
        float s = Mathf.SmoothStep(0, 1, slide);
        top.body.SetLocalPositionAndRotation(Aside * s, Quaternion.Euler(0, -14 * s, top.tilt - 22 * s));
        under.body.SetLocalPositionAndRotation(new Vector3(0.0015f, 0.001f, 0.002f), Quaternion.Euler(0, 0, under.tilt));
        // Quick enough to stay on the one it draws aside, and to go out for the one it brings back.
        float off = Vector3.Distance(grasp.localPosition, top.body.localPosition), part = off < 0.001f ? 1 : Mathf.Clamp01(2.2f * Time.deltaTime / off);
        grasp.SetLocalPositionAndRotation(Vector3.Lerp(grasp.localPosition, top.body.localPosition, part), Quaternion.Slerp(grasp.localRotation, top.body.localRotation, part));
        Hint.Offer(Photos.When(Photos.All[at].hours));
    }
}
