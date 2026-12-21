using System.Collections.Generic;
using UnityEngine;

/// A stake in the shallows by the camp with the evening's kept fish on a cord, hanging in the water by the gills, heads at the surface: the camper's bag, shown.
/// Cooking takes them off it, the next first, as Camper.TakeFish does.
public class Stringer : MonoBehaviour
{
    public Transform stake;
    Camper camper;
    Angler angler;
    Transform eye;
    readonly List<Fish> hung = new();
    readonly Dictionary<string, Stack<Fish>> spare = new();
    int shown = -1;
    float wait;

    void Start()
    {
        camper = FindAnyObjectByType<Camper>();
        angler = FindAnyObjectByType<Angler>();
        eye = Camera.main ? Camera.main.transform : null;
    }

    void Update()
    {
        if (!camper || !angler || !eye || !stake) return;
        if ((eye.position - stake.position).sqrMagnitude > 50 * 50) return;
        if (camper.FishInBag != shown) Restring();
        // Round the stake, below the surface, each a little deeper than the last; they stir as the water moves.
        float level = Wildlife.Still(stake.position), dt = Time.deltaTime;
        for (int i = 0; i < hung.Count; i++)
        {
            float a = i * 2.4f + Mathf.Sin(Time.time * 0.4f + i) * 0.15f;
            var mouth = new Vector3(stake.position.x + Mathf.Cos(a) * 0.12f, level + 0.03f - 0.02f * i, stake.position.z + Mathf.Sin(a) * 0.12f);
            hung[i].Hang(mouth, eye.position, dt, 0.03f);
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
        shown = camper.FishInBag;
    }
}
