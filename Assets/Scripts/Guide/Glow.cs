using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// Draws the eye to things: a softly pulsing outline round a model, or a ring round a place that has none (a swarm, a rise on the water).
///   Glow.Show(renderer, Glow.Warm, 0.3f);              // call it again as long as it should last; it fades in and out by itself
///   Glow.At(position, 0.4f, Glow.Warm, 0.3f);
/// The alpha of the colour is how strong it is. Drawn by GlowPass; does nothing when the player has switched the guide off.
public static class Glow
{
    public static readonly Color Warm = new(1, 0.72f, 0.25f, 0.7f), Bright = new(1, 0.86f, 0.5f, 1), Water = new(0.45f, 0.85f, 1, 0.7f);

    static bool Off => Settings.Now.guide == 0;

    public class Shape
    {
        public Renderer look; // none: a ring
        public Vector3 at;
        public float radius, tall, until, level; // tall: half the straight side of an upright one, a column's; below 0 it lies flat, at -1 with a dot in the middle, at -1.25 filled, at -1.4 with two feet, at -2 in pieces, a little raised, and seen through what stands before it
        public Color colour;
        public int parts; // 0 for a ring
        public Texture cut; // the picture a leaf is cut out of
    }

    /// Things that come and go by themselves and have no body to outline (a rise, a swarm): they are shown and named while the player looks round.
    ///   Glow.Note("물고기", position, 0.5f, 8);    // again as long as it is there; a rise once, with the seconds it stays worth casting to
    /// `called`, 0 to 1: outlined and named without being asked for, as strongly.
    public static void Note(string name, Vector3 at, float radius, float seconds, float tall = 0, float called = 0)
    {
        for (int i = noted.Count - 1; i >= 0; i--) if (Time.time > noted[i].until || noted[i].name == name && (noted[i].at - at).sqrMagnitude < Same * Same) noted.RemoveAt(i);
        noted.Add((name, at, radius, Time.time + seconds, tall, called));
    }
    static readonly List<(string name, Vector3 at, float radius, float until, float tall, float called)> noted = new();
    internal static List<(string name, Vector3 at, float radius, float until, float tall, float called)> Noted { get { noted.RemoveAll(n => Time.time > n.until); return noted; } }

    public static readonly List<Shape> Shapes = new();
    /// What is sunk in it never shows: a block or a tent peg ends at the ground.
    public static Terrain Ground;
    /// How strongly the parts behind something show, 0 to 1: only while the player looks round.
    public static float Through;
    static readonly Dictionary<Renderer, Shape> known = new();
    static readonly Dictionary<Transform, Renderer> covered = new();
    /// A thing out of sight under another has no outline through it: the one over it is outlined instead, or nothing if there is none to show.
    public static void Cover(Transform thing, bool under, Renderer over = null) { if (under) covered[thing] = over; else covered.Remove(thing); }
    static readonly Dictionary<(Component, bool), Renderer[]> wholes = new();
    /// Where the player looks from: what is farther off than some steps is drawn from its coarser model.
    public static Vector3 Eye;
    const float Coarse = 5;
    const float Fade = 0.25f, Same = 0.6f; // seconds; metres within which a ring is taken for the one before

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { Shapes.Clear(); known.Clear(); wholes.Clear(); noted.Clear(); covered.Clear(); }

    public static void Show(Renderer look, Color colour, float seconds)
    {
        if (Off || !look) return;
        if (!known.TryGetValue(look, out var s))
        {
            var skins = look.sharedMaterials;
            var skin = skins.Length > 0 ? skins[0] : null;
            known[look] = s = new Shape { look = look, parts = Mathf.Max(1, skins.Length), cut = skin && skin.IsKeywordEnabled("_ALPHATEST_ON") && skin.HasTexture("_BaseColorMap") ? skin.GetTexture("_BaseColorMap") : null };
            Shapes.Add(s);
        }
        (s.colour, s.until) = (colour, Time.time + seconds);
    }

    /// Every model of a thing; of one with levels of detail the finest, or the next one from farther off.
    public static void Show(Component thing, Color colour, float seconds)
    {
        if (Off || !thing) return;
        if (covered.TryGetValue(thing.transform, out var over)) { Show(over, colour, seconds); return; }
        foreach (var r in Whole(thing)) if (r && r.enabled && r.gameObject.activeInHierarchy) Show(r, colour, seconds);
    }

    /// As Show, but it never dims what is already shown brighter.
    internal static void Hum(Component thing, Color colour, float seconds)
    {
        if (Off || !thing) return;
        if (covered.TryGetValue(thing.transform, out var over) && !over) return;
        foreach (var r in over ? new[] { over } : Whole(thing)) if (r && r.enabled && r.gameObject.activeInHierarchy && !(known.TryGetValue(r, out var s) && s.colour.a > colour.a && Time.time < s.until)) Show(r, colour, seconds);
    }

    static Renderer[] Whole(Component thing)
    {
        if (wholes.Count > 400) wholes.Clear(); // what grew along the way is gone again
        var key = (thing, (thing.transform.position - Eye).sqrMagnitude > Coarse * Coarse);
        return wholes.TryGetValue(key, out var looks) ? looks : wholes[key] = Models(thing, key.Item2);
    }

    static Renderer[] Models(Component thing, bool coarse)
    {
        var all = new List<Renderer>();
        foreach (var r in thing.GetComponentsInChildren<Renderer>(true))
            if (r is MeshRenderer or SkinnedMeshRenderer && r.shadowCastingMode != ShadowCastingMode.ShadowsOnly && r.sharedMaterial && r.sharedMaterial.renderQueue < 2900) all.Add(r); // no flames, no water
        foreach (var group in thing.GetComponentsInChildren<LODGroup>(true))
        {
            var lods = group.GetLODs();
            int one = coarse && lods.Length > 1 && lods[1].renderers.Length > 0 ? 1 : 0;
            for (int i = 0; i < lods.Length; i++) foreach (var r in lods[i].renderers) if (System.Array.IndexOf(lods[one].renderers, r) < 0) all.Remove(r);
        }
        // Strewn flat over the ground and cut out of a picture, as the ashes round the fire: each crumb would get a ring of its own.
        if (all.FindAll(r => !(r.sharedMaterial.IsKeywordEnabled("_ALPHATEST_ON") && r.bounds.size.y < r.bounds.size.x * 0.15f)) is { Count: > 0 } solid) all = solid;
        // The rings along a rod and the like: a draw each, and nothing to be seen of their edge.
        float most = 0;
        foreach (var r in all) most = Mathf.Max(most, r.bounds.size.magnitude);
        all.RemoveAll(r => r.bounds.size.magnitude < most * 0.06f);
        return all.ToArray();
    }

    /// Given `last`, what it returned the time before, that ring moves on however fast the place does.
    public static Shape At(Vector3 at, float radius, Color colour, float seconds, float tall = 0, Shape last = null)
    {
        if (Off) return null;
        var s = last != null && Shapes.Contains(last) ? last : null;
        if (s == null) foreach (var o in Shapes) if (o.parts == 0 && o.tall == tall && (o.at - at).sqrMagnitude < Same * Same) { s = o; break; }
        if (s == null) Shapes.Add(s = new Shape());
        (s.at, s.radius, s.tall, s.colour, s.until) = (at, radius, tall, colour, Time.time + seconds);
        return s;
    }

    /// Nothing glows any more, at once: between the pictures of a check.
    public static void Clear() { Shapes.Clear(); known.Clear(); }

    /// Once a frame, before it is drawn. True while there is something to draw.
    public static bool Tick(float dt)
    {
        for (int i = Shapes.Count - 1; i >= 0; i--)
        {
            var s = Shapes[i];
            bool gone = s.parts > 0 && !s.look, on = !Off && Time.time < s.until;
            s.level = Mathf.MoveTowards(s.level, on ? 1 : 0, dt / Fade);
            if (!gone && (on || s.level > 0)) continue;
            if (s.parts > 0) known.Remove(s.look);
            Shapes.RemoveAt(i);
        }
        return Shapes.Count > 0;
    }
}
