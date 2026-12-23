using UnityEngine;
using UnityEngine.Rendering;

/// The eye never looks into a stone, whatever brought it there: kneeling, leaning, a boat under an overhang. Last in the frame, what the near plane touches pushes the eye out the shortest way;
/// once the picture is drawn, the eye is back where the others put it, so none of them has to know. Walker adds it to the camera. The climber's head has a rule of its own (ClimbSim.headBack).
[DefaultExecutionOrder(1000)]
public class ClearEye : MonoBehaviour
{
    const float Back = 0.5f; // metres a second towards where the eye belongs

    static readonly Collider[] near = new Collider[16];
    static readonly RaycastHit[] hits = new RaycastHit[16];
    static SphereCollider ball;

    Camera cam;
    Climber climber;
    Vector3 off, own, hung; // own: where the others put the eye, in the body's space; hung: what its children were moved by, in the eye's
    bool moved;

    void Awake()
    {
        cam = GetComponent<Camera>();
        climber = GetComponentInParent<Climber>();
    }

    void OnEnable() => RenderPipelineManager.endCameraRendering += Drawn;
    void OnDisable() { RenderPipelineManager.endCameraRendering -= Drawn; PutBack(); }
    void Drawn(ScriptableRenderContext context, Camera drawn) { if (drawn == cam) PutBack(); }

    void PutBack()
    {
        if (!moved) return;
        moved = false;
        transform.localPosition = own;
        Hang(-hung);
    }

    void LateUpdate()
    {
        PutBack(); // when nothing was drawn
        off = climber && climber.Climbing ? Vector3.MoveTowards(off, Vector3.zero, Back * Time.deltaTime) : Off(transform.position, off, Reach(cam), Time.deltaTime, ~(1 << Bather.Water), transform.root);
        if (off == Vector3.zero) return;
        moved = true;
        own = transform.localPosition;
        transform.position += off;
        Hang(hung = -transform.InverseTransformVector(off));
    }

    /// The rod hangs on the eye and the hands do not: only the view moves.
    void Hang(Vector3 by) { for (int i = 0; i < transform.childCount; i++) transform.GetChild(i).localPosition += by; }

    /// From the eye to the corners of the near plane.
    public static float Reach(Camera cam)
    {
        float up = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), side = up * cam.aspect;
        return cam.nearClipPlane * Mathf.Sqrt(1 + up * up + side * side);
    }

    /// How far from `at` the eye is drawn, given how far it was in the last frame. It follows the surface that holds it out: a shell of rock is only felt at its surface, not from deep within.
    public static Vector3 Off(Vector3 at, Vector3 off, float reach, float dt, int layers, Transform self)
    {
        off = Vector3.MoveTowards(off, Vector3.zero, Back * dt);
        // Past the stone, or out of it on another side: the way back would lead through it.
        if (off.sqrMagnitude > reach * reach && Beyond(at, off, layers)) off = Vector3.zero;
        int n = Physics.OverlapSphereNonAlloc(at + off, reach, near, layers, QueryTriggerInteraction.Ignore);
        if (n == 0) return off;
        if (!ball)
        {
            ball = new GameObject("Eye's ball") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<SphereCollider>();
            ball.isTrigger = true;
            ball.transform.position = Vector3.down * 9000; // switched off, it would touch nothing at all
        }
        ball.radius = reach;
        for (int pass = 0; pass < 4; pass++) // two stones may hand it to one another
        {
            bool free = true;
            for (int i = 0; i < n; i++)
            {
                var c = near[i];
                // What is hollow or thick. Tents and pots are closed hulls that one may be inside of or bent over, and what the player holds goes with the eye.
                if (c is not (MeshCollider { convex: false } or CapsuleCollider) || c.transform.root == self) continue;
                if (!Physics.ComputePenetration(ball, at + off, Quaternion.identity, c, c.transform.position, c.transform.rotation, out var way, out float deep) || deep < 1e-4f) continue;
                off += way * deep;
                free = false;
            }
            if (free) break;
        }
        return off;
    }

    /// Stones between the eye's own place and where it is held, and none of them round it: seen from inside, a stone's first face is a back.
    static bool Beyond(Vector3 at, Vector3 off, int layers)
    {
        bool were = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true;
        int n = Physics.RaycastNonAlloc(at, off, hits, off.magnitude, layers, QueryTriggerInteraction.Ignore);
        Physics.queriesHitBackfaces = were;
        for (int i = 0; i < n; i++) if (Vector3.Dot(hits[i].normal, off) > 0) return false;
        return n > 0;
    }
}
