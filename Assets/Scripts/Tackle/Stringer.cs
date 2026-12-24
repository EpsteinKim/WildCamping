using System.Collections.Generic;
using UnityEngine;

/// A stake in the shallows by the camp with the evening's kept fish on a cord, hanging in the water by the gills, heads at the surface: the camper's bag, shown.
/// Cooking takes them off it, the next first, as Camper.TakeFish does.
public class Stringer : MonoBehaviour
{
    public Transform stake;
    /// For the cords from the stake to each gill: thin and dark.
    public Material cord;
    readonly List<LineRenderer> cords = new();
    Camper camper;
    Angler angler;
    Transform eye;
    readonly List<Fish> hung = new();
    readonly Dictionary<string, Stack<Fish>> spare = new();
    int shown = -1;
    Renderer post;
    float wait;

    void Start()
    {
        camper = FindAnyObjectByType<Camper>();
        angler = FindAnyObjectByType<Angler>();
        eye = Camera.main ? Camera.main.transform : null;
        var wood = transform.parent ? transform.parent.Find("Stringer stake") : null; // LiesBuilder sets it beside this
        if (wood) post = wood.GetComponent<Renderer>();
    }

    void Update()
    {
        if (!camper || !angler || !eye || !stake) return;
        if ((eye.position - stake.position).sqrMagnitude > 50 * 50) return;
        // Nobody sees a fish or the stake come and go: only while the eye is turned away, and at the start.
        if (camper.FishInBag != shown && (shown < 0 || Vector3.Angle(eye.forward, stake.position - eye.position) > 75)) Restring();
        // Round the stake, below the surface, each a little deeper than the last; they stir as the water moves.
        float level = Wildlife.Still(stake.position), dt = Time.deltaTime;
        for (int i = 0; i < hung.Count; i++)
        {
            float a = i * 2.4f + Mathf.Sin(Time.time * 0.4f + i) * 0.15f;
            var mouth = new Vector3(stake.position.x + Mathf.Cos(a) * 0.12f, level + 0.03f - 0.02f * i, stake.position.z + Mathf.Sin(a) * 0.12f);
            hung[i].Hang(mouth, eye.position, dt, 0.03f);
            // From the fork just above the water, along the surface, to the gill.
            var from = new Vector3(stake.position.x, level + 0.06f, stake.position.z);
            for (int k = 0; k < 4; k++) cords[i].SetPosition(k, Vector3.Lerp(from, mouth, k / 3f) + Vector3.down * (0.015f * Mathf.Sin(k / 3f * Mathf.PI)));
        }
    }

    void Restring()
    {
        foreach (var f in hung) { f.gameObject.SetActive(false); if (!spare.TryGetValue(f.name, out var s)) spare[f.name] = s = new(); s.Push(f); }
        hung.Clear();
        int n = 0;
        foreach (var (kg, kind) in camper.Bag)
        {
            if (n++ >= 8) break; // more than that are in the bag behind the tent
            var who = Species.Of(kind) ?? Species.All[0];
            Fish body;
            if (spare.TryGetValue(who.model, out var stack) && stack.Count > 0) body = stack.Pop();
            else { body = Instantiate(angler.fishes[System.Array.IndexOf(Species.Models, who.model)], transform); body.name = who.model; Bounce.On(body); }
            body.gameObject.SetActive(true);
            body.Weigh(kg);
            body.Dye(who.tint);
            hung.Add(body);
        }
        while (cords.Count < hung.Count)
        {
            var line = new GameObject("Stringer cord").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            (line.positionCount, line.widthMultiplier, line.sharedMaterial, line.shadowCastingMode) = (4, 0.004f, cord, UnityEngine.Rendering.ShadowCastingMode.Off);
            cords.Add(line);
        }
        for (int i = 0; i < cords.Count; i++) cords[i].gameObject.SetActive(i < hung.Count);
        shown = camper.FishInBag;
        if (post) post.enabled = shown > 0; // knocked in for the first fish kept: empty it stood dark in the glitter before the bank and was taken for the float
    }
}
