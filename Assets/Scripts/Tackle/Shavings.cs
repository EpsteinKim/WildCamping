using UnityEngine;

/// What the knife takes off (Whittling): with each stroke a curl of pale wood that grows on the edge and a dark flake of bark. They drop between the hands and lie by the fire
/// until the next lure is whittled or one has walked off. A dozen at most, made once; a chore only so that the camp's clock moves it, it never has the hands.
public class Shavings : Chore
{
    const int Most = 12;
    const float Off = 0.6f, Drag = 6, Leave = 12; // share of the stroke at which the curl comes off; per second: light things sink slowly; m
    readonly Transform[] bits = new Transform[Most]; // even: curl, odd: flake
    readonly Vector3[] speed = new Vector3[Most];
    readonly Quaternion[] lies = new Quaternion[Most];
    readonly float[] floor = new float[Most];
    readonly bool[] falls = new bool[Most];
    int next, grows = -1; // the curl on the edge, or -1
    float last;
    bool cut;

    public override string Offer(CampSpot spot) => "";
    public override void Use(CampSpot spot) { }

    /// Once a frame while the wood is cut: the edge, the way it goes, what is up from the wood, and how far through the stroke it is, 0 to 1.
    public void Cut(Vector3 edge, Vector3 along, Vector3 up, float stroke)
    {
        if (!bits[0]) Make();
        cut = true;
        if (stroke < last) Drop();
        last = stroke;
        if (stroke >= Off) { Drop(); return; }
        if (stroke < 0.12f) return;
        if (grows < 0)
        {
            grows = next;
            next = (next + 2) % Most;
            Show(grows + 1, edge, along, up);
            Let(grows + 1, along * 0.1f + up * 0.35f);
            Show(grows, edge, along, up);
        }
        // The curl rolls up before the blade as it goes.
        bits[grows].SetPositionAndRotation(edge, Quaternion.LookRotation(along, up));
        bits[grows].localScale = Size(grows) * Mathf.Lerp(0.15f, 1, (stroke - 0.12f) / (Off - 0.12f));
    }

    public override void Tick(float dt, Press press)
    {
        if (!cut) Drop(); // the knife was put down in the middle of a stroke
        cut = false;
        for (int i = 0; i < Most; i++)
        {
            var bit = bits[i];
            if (!bit || !bit.gameObject.activeSelf || i == grows) continue;
            if (!falls[i]) { if ((bit.position - transform.position).sqrMagnitude > Leave * Leave) bit.gameObject.SetActive(false); continue; }
            speed[i] += (Physics.gravity - speed[i] * Drag) * dt;
            var at = bit.position + speed[i] * dt;
            falls[i] = at.y > floor[i];
            if (!falls[i]) at.y = floor[i];
            bit.SetPositionAndRotation(at, falls[i] ? Quaternion.AngleAxis(400 * dt, lies[i] * Vector3.right) * bit.rotation : lies[i]);
        }
    }

    void Drop()
    {
        if (grows < 0) return;
        Let(grows, bits[grows].forward * 0.25f + Vector3.up * 0.2f);
        grows = -1;
    }

    void Show(int i, Vector3 at, Vector3 along, Vector3 up)
    {
        falls[i] = false;
        bits[i].SetPositionAndRotation(at, Quaternion.LookRotation(along, up));
        bits[i].localScale = Size(i);
        bits[i].gameObject.SetActive(true);
    }

    void Let(int i, Vector3 way)
    {
        falls[i] = true;
        speed[i] = way + new Vector3(Mathf.Sin(i * 5.1f), 0, Mathf.Cos(i * 3.7f)) * 0.12f;
        var from = bits[i].position;
        bool hit = Physics.Raycast(from, Vector3.down, out var ground, 3, ~0, QueryTriggerInteraction.Ignore);
        floor[i] = hit ? ground.point.y + 0.001f : from.y - 1.2f;
        lies[i] = Quaternion.FromToRotation(Vector3.up, hit ? ground.normal : Vector3.up) * Quaternion.Euler(0, i * 137, i % 2 == 0 ? i % 4 * 45 : i % 4 == 1 ? 180 : 0);
    }

    /// No two alike; every other curl rolls the other way.
    static Vector3 Size(int i) => new Vector3(i % 4 == 0 ? 1 : -1, 1, 1) * (0.8f + 0.09f * (i * 5 % 7));

    void Make()
    {
        var angler = GetComponent<Angler>();
        for (int i = 0; i < Most; i++)
        {
            bits[i] = new GameObject(i % 2 == 0 ? "Curl of wood" : "Flake of bark").transform;
            var part = angler.CarvedPart(i % 2 == 0 ? "curl" : "flake", bits[i], angler.carvedSkin);
            part.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bits[i].gameObject.SetActive(false);
        }
    }

    void OnDestroy() { foreach (var bit in bits) if (bit) Pot.Discard(bit.gameObject); }
}
