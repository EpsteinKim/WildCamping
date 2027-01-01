using System.Linq;
using UnityEngine;

/// Polarised glasses (Glasses) off and on, side by side, in Logs/hands/<n>: the same place, moment and look. One of these names in Logs/hands/what.txt a run.
public static partial class HandsCheck
{
    static void GlassesNoon() => GlassesFish("noon", 12, false);
    static void GlassesNear() => GlassesFish("near", 12, false, 3.5f);
    static void GlassesCloud() => GlassesFish("overcast", 12, true);
    static void GlassesDusk() => GlassesFish("dusk", 19.3f, false);
    static void GlassesGlitter() => Run(() =>
    {
        GlassesSize();
        double clock = GlassesHour(17.7f, false);
        var way = -Object.FindAnyObjectByType<Day>().sun.transform.forward; way.y = 0;
        player.transform.rotation = Quaternion.LookRotation(way);
        cam.transform.localRotation = Quaternion.Euler(12, 0, 0);
        GlassesPair(clock); cam.transform.localRotation = Quaternion.Euler(35, 0, 0); GlassesPair(clock);
        Sheet("glasses-glitter");
        (Wide, High, Columns) = (800, 600, 4);
    });
    static void GlassesBrook() => Run(() =>
    {
        GlassesSize();
        double clock = GlassesHour(12.3f, false);
        float whole = Brook.Down[^1].s;
        foreach (var (share, side, ahead) in new[] { (0.5f, 1, 5f), (0.85f, -1, 5f) })
        {
            float s = whole * share;
            var k = Brook.Down.First(d => d.s >= s); var to = Brook.Down.First(d => d.s >= s - ahead);
            var p = k.at + new Vector2(k.along.y, -k.along.x) * (side * (k.half + 0.4f));
            var at = new Vector3(p.x, 0, p.y); at.y = Ground(at);
            player.transform.position = at; cam.transform.rotation = Quaternion.LookRotation(new Vector3(to.at.x, to.level, to.at.y) - cam.transform.position);
            GlassesPair(clock);
        }
        Sheet("glasses-brook");
        (Wide, High, Columns) = (800, 600, 4);
    });

    static void GlassesSize()
    {
        (Wide, High, Columns) = (1280, 720, 2);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
    }
    /// A day on which that hour is clear, or under a closed dry sky.
    static double GlassesHour(float hour, bool cloud)
    {
        double clock = Enumerable.Range(2, 400).Select(d => d * 24 + (double)hour).First(c => Weather.At(c, 0) is var s && s.Rain <= 0 && s.Wet <= 0 && (cloud ? s.Cloud > 0.8f : s.Cloud < 0.1f));
        Object.FindAnyObjectByType<Day>().Show(clock);
        Settle(cam, player);
        return clock;
    }
    static void GlassesPair(double clock)
    {
        foreach (float on in new[] { 0f, 1f }) { Glasses.On = on; Object.FindAnyObjectByType<Day>().Show(clock); Shot(null, null, 60); }
        Glasses.On = 0;
    }
    /// A crucian of 0.4 kg and a trout of 2 kg, `far` off and 0.45 m under, off and on, and four times as large below.
    static void GlassesFish(string name, float hour, bool cloud, float far = 6) => Run(() =>
    {
        GlassesSize();
        double clock = GlassesHour(hour, cloud);
        foreach (var (kind, kg, strength) in new[] { ("붕어", 0.4f, 5f), ("무지개송어", 2f, 14f) })
        {
            Hooked(kg, far, 0.8f, strength, kind);
            var at = angler.Sim.FishPosition; at.y = Of<float>(angler, "waterAt") - 0.45f;
            typeof(FishingSim).GetProperty("FishPosition").SetValue(angler.Sim, at);
            Step(0.5f);
            cam.transform.localRotation = Quaternion.Euler(16, 0, 0);
            Of<Fish>(angler, "fish").transform.position += cam.transform.right * 0.7f; // or the float and its mirror stand before it
            var fish = Of<Fish>(angler, "fish").transform.position;
            GlassesPair(clock);
            Debug.Log($"GLASSES {name} {kind}: fish {fish}, {Vector3.Distance(fish, cam.transform.position):0.0} m from the eye, {Vector3.Angle(Vector3.up, cam.transform.position - fish):0} degrees, {angler.Veiled}");
            foreach (float on in new[] { 0f, 1f })
            {
                Glasses.On = on; Object.FindAnyObjectByType<Day>().Show(clock);
                Shot(cam.transform.position, fish, 15); // the same eye through a long lens
            }
            Glasses.On = 0;
            typeof(FishingSim).GetProperty("Fish").SetValue(angler.Sim, FishState.None); Step(0.2f);
        }
        Sheet("glasses-" + name);
        (Wide, High, Columns) = (800, 600, 4);
    });
}
