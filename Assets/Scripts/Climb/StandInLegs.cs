using UnityEngine;

/// The climber's own body on the wall, below the arms: a jacket gathered under a belt, its shoulders from Tools/make_shoulders.py, which go over into the arms' sleeves, trousers from Tools/make_trousers.py, whose folds follow the bend of the knee, over rock shoes from Tools/make_shoe.py. It only reads the sim, so deleting it breaks nothing. The arms are in Hands.
[DefaultExecutionOrder(61)]
[RequireComponent(typeof(Climber))]
public class StandInLegs : MonoBehaviour
{
    public GameObject left, right, trunk, shoulders, boot;
    public Material trousers, shoe, jacket, coat, belt;

    const float Thigh = 0.45f, Shin = 0.44f;
    static readonly float[] Bent = { 0, 45, 90, 118 }; // the shapes of the cloth, bend_45 and on

    Climber climber;
    GameObject root;
    Transform body, yoke;
    static readonly Vector3 Raised = new Vector3(0.22f, -0.30f, 0.90f).normalized; // the right upper arm as Tools/make_shoulders.py saves it
    readonly Transform[] upper = new Transform[2];
    readonly Quaternion[] upperRest = new Quaternion[2];
    readonly SkinnedMeshRenderer[] cloth = new SkinnedMeshRenderer[2];
    readonly Transform[] thigh = new Transform[2], shin = new Transform[2], shoes = new Transform[2];
    Quaternion thighRest, shinRest;

    void Start() => Setup();
    void LateUpdate() => Draw();

    public void Setup()
    {
        climber = GetComponent<Climber>();
        if (!boot) return; // a world saved before there were shoes
        root = new GameObject("Stand-in legs");
        for (int h = 0; h < 2; h++)
        {
            var leg = Instantiate(h == 0 ? left : right, root.transform, false);
            cloth[h] = leg.GetComponentInChildren<SkinnedMeshRenderer>();
            cloth[h].sharedMaterial = trousers;
            cloth[h].updateWhenOffscreen = true; // its box is that of the straight leg
            foreach (var t in leg.GetComponentsInChildren<Transform>())
                if (t.name == "thigh") (thigh[h], thighRest) = (t, t.rotation);
                else if (t.name == "shin") (shin[h], shinRest) = (t, t.rotation);
            shoes[h] = Instantiate(boot, root.transform, false).transform;
            shoes[h].GetComponentInChildren<MeshRenderer>().sharedMaterial = shoe;
            if (h == 0) shoes[h].localScale = new Vector3(-1, 1, 1); // the model is the right one
        }
        body = Instantiate(trunk, root.transform, false).transform;
        foreach (var r in body.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = r.name == "belt" ? belt : r.name == "zip" ? shoe : jacket; // the zip's teeth are the sock's ribs
        if (shoulders) // none in a world saved before there were any
        {
            (yoke = new GameObject("Shoulders").transform).SetParent(root.transform, false);
            var r = Instantiate(shoulders, yoke, false).GetComponentInChildren<SkinnedMeshRenderer>();
            r.sharedMaterial = coat;
            r.updateWhenOffscreen = true;
            foreach (var t in yoke.GetComponentsInChildren<Transform>())
                if (t.name.StartsWith("upper_")) { int h = t.name == "upper_L" ? 0 : 1; (upper[h], upperRest[h]) = (t, t.rotation); }
            Bounce.On(yoke); Bounce.On(body); // one cloth with the sleeves, in the same light
        }
        root.SetActive(false);
    }

    public void Draw()
    {
        if (!root) return;
        root.SetActive(climber.Climbing);
        if (!climber.Climbing) return;
        var spine = climber.Spine;
        body.SetPositionAndRotation(climber.Sim.Hips, Quaternion.LookRotation(Vector3.ProjectOnPlane(-climber.Sim.Out, spine), spine));
        if (yoke)
        {
            yoke.SetPositionAndRotation(body.position, body.rotation);
            for (int h = 0; h < 2; h++)
            {
                var arm = climber.Hands[h];
                var raised = body.rotation * Vector3.Scale(Raised, new Vector3(2 * h - 1, 1, 1));
                upper[h].SetPositionAndRotation(arm.Shoulder, Quaternion.FromToRotation(raised, arm.Elbow - arm.Shoulder) * body.rotation * upperRest[h]);
            }
        }
        for (int h = 0; h < 2; h++)
        {
            int side = h == 0 ? -1 : 1;
            var sim = climber.Sim;
            Vector3 hip = sim.Hip(2 + h, sim.Hips), sole = sim.LimbAt(2 + h);
            var normal = sim.Limbs[2 + h].On ? sim.Limbs[2 + h].Hold.Normal : Vector3.up;
            var toe = Vector3.ProjectOnPlane(-sim.Out + sim.Right * (side * 0.35f) + Vector3.up * 0.1f, normal).normalized;
            // The ball of the foot is on the hold, the heel hangs behind it.
            var heel = sole - toe * 0.13f + normal * 0.038f;
            shoes[h].SetPositionAndRotation(heel, Quaternion.LookRotation(toe, normal));
            var ankle = heel + toe * 0.02f + normal * 0.05f;
            var hint = sim.Out * 0.5f + sim.Right * side + Vector3.up * 0.3f;
            var knee = HandShape.Middle(hip, ankle, Thigh, Shin, hint);
            var front = Vector3.ProjectOnPlane(hint, ankle - hip); // where the kneecap looks
            Hang(thigh[h], thighRest, hip, knee, front);
            Hang(shin[h], shinRest, knee, ankle, front);
            float bend = Vector3.Angle(knee - hip, ankle - knee);
            for (int i = 1; i < Bent.Length; i++)
                cloth[h].SetBlendShapeWeight(i - 1, 100 * (bend < Bent[i] || i == Bent.Length - 1 ? Mathf.InverseLerp(Bent[i - 1], Bent[i], bend) : Mathf.InverseLerp(Bent[i + 1], Bent[i], bend)));
        }
    }

    /// The model hangs down with its kneecap forward.
    static void Hang(Transform bone, Quaternion rest, Vector3 from, Vector3 to, Vector3 front)
    {
        Vector3 up = (from - to).normalized;
        bone.SetPositionAndRotation(from, Quaternion.LookRotation(Vector3.ProjectOnPlane(front, up), up) * rest);
    }
}
