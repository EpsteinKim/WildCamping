using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// What the place itself sounds like: lake, wind in the trees and on the heights, birds, insects, owl and loon.
public class Ambience : MonoBehaviour
{
    public Terrain ground;
    public AudioClip treesSoft, treesStrong, windOpen, windHigh, lakeCalm, lakeWaves, crickets;
    public AudioClip[] birds, owls, loons, trunks;
    /// Wavelets on a pebble beach and in hollows of rock; on sand, mud and grass only the lapping.
    public AudioClip[] pebbles, slaps;
    /// A bee going past the ear on a warm, still day.
    public AudioClip[] bees;
    /// A woodpecker drumming far off in the wood, mornings.
    public AudioClip[] drums;
    /// Grasshoppers singing in sunny grass by day.
    public AudioClip grasshoppers;

    /// The hour of the day, 0..24. The day clock sets this: Ambience.Hour = () => clock.Hour;
    public static Func<float> Hour = () => 18.5f;

    /// 1 between two hours, rising and falling over `ramp` hours inside them. Works across midnight.
    public static float Between(float from, float to, float ramp)
    {
        float since = Mathf.Repeat(Hour() - from, 24), length = Mathf.Repeat(to - from, 24);
        return since < length ? Mathf.Clamp01(Mathf.Min(since, length - since) / ramp) : 0;
    }

    /// Metres to the water's edge, negative on the lake, and the nearest point of that edge.
    public static float Shore(Vector3 at, out Vector3 edge)
    {
        const float step = 4;
        float s = Landscape.ShoreDistance(at.x, at.z);
        // ShoreDistance is stretched; its slope turns it into metres.
        var slope = new Vector2(Landscape.ShoreDistance(at.x + step, at.z) - s, Landscape.ShoreDistance(at.x, at.z + step) - s) / step;
        float steep = Mathf.Max(slope.magnitude, 0.3f), metres = s / steep;
        edge = new Vector3(at.x - slope.x / steep * metres, 0, at.z - slope.y / steep * metres);
        return metres;
    }

    const int Sides = 4, Swarms = 4;
    const float Reach = 18;

    /// Sings a few songs from one perch, then is quiet and moves on.
    class Singer
    {
        public AudioClip[] songs;
        public Func<float> awake; // 0..1 by the hour
        public Vector2 pause, rest, away;
        public int most;
        public float volume, near, high;
        public bool onLake;
        public float wait;
        public int left;
        public Vector3 perch;
    }

    Transform ear;
    Woods woods;
    AudioSource open, high, calm, waves, shins;
    readonly AudioSource[] meadow = new AudioSource[2];
    int grassLayer = -1;
    readonly AudioSource[] soft = new AudioSource[Sides], strong = new AudioSource[Sides], swarms = new AudioSource[Swarms];
    readonly float[] dense = new float[Sides];
    Singer[] singers;
    float rough = 0.5f, bare, moved, sheltered, hush, chorus, lap, buzz = 60;
    int beach = -1, pebbleLayer = -1; // beach: 0 soft, 1 pebbles, 2 rock

    void Start()
    {
        ear = Camera.main.transform;
        woods = new Woods(ground);
        open = Voices.Source("Open wind", transform, windOpen, 0);
        high = Voices.Source("High wind", transform, windHigh, 0);
        calm = Voices.Source("Lapping", transform, lakeCalm, 7);
        waves = Voices.Source("Waves", transform, lakeWaves, 7);
        shins = Voices.Source("Lapping at the legs", transform, lakeCalm, 0.8f);
        for (int i = 0; i < 2; i++)
        {
            meadow[i] = Voices.Source("Grasshoppers " + i, transform, grasshoppers, 6);
            meadow[i].pitch = 0.95f + 0.1f * i;
            meadow[i].transform.position = Vector3.down * 1000;
        }
        shins.pitch = 1.3f; // small water against a small thing
        for (int i = 0; i < Sides; i++)
        {
            // Always the same short way off, so distance must not change them.
            soft[i] = Voices.Source("Trees " + i, transform, treesSoft, Reach * 2);
            strong[i] = Voices.Source("Trees in a gust " + i, transform, treesStrong, Reach * 2);
            soft[i].spread = strong[i].spread = 80;
        }
        for (int i = 0; i < Swarms; i++)
        {
            swarms[i] = Voices.Source("Crickets " + i, transform, crickets, 9);
            swarms[i].pitch = 0.68f + 0.07f * i;
            swarms[i].transform.position = Vector3.down * 1000; // too far, so it is placed when first needed
        }

        singers = new Singer[10];
        for (int i = 0; i < 6; i++)
        {
            float shy = i / 6f; // fewer sing outside the dawn chorus
            singers[i] = new Singer
            {
                songs = birds, // Before rain they fall silent one after the other; as it clears they all begin at once.
                awake = () => Mathf.Clamp01(Mathf.Max(Between(4, 9, 1), 0.35f * Between(8, 18, 1) * (1 - 0.6f * Between(11.5f, 15, 1)), 0.5f * Between(17, 20.5f, 1), 0.85f * chorus * Between(4.5f, 20, 0.5f)) - shy * 0.6f) * (1 - hush),
                pause = new Vector2(2.5f, 8), rest = new Vector2(20, 60), away = new Vector2(14, 75), most = 6, volume = 0.75f, near = 20, high = 9,
            };
        }
        singers[6] = new Singer { songs = owls, awake = () => Between(20.5f, 4.5f, 1), pause = new Vector2(4, 10), rest = new Vector2(50, 170), away = new Vector2(45, 130), most = 5, volume = 1, near = 25, high = 11 }; // far off in the wood, never at the ear
        singers[7] = new Singer { songs = loons, awake = () => Mathf.Max(Between(19, 23, 1), 0.3f * Between(23, 2, 0.5f), Between(4, 7, 1)), pause = new Vector2(7, 20), rest = new Vector2(90, 260), away = new Vector2(90, 260), most = 3, volume = 0.8f, near = 70, onLake = true };
        // Trunks that lean on one another, now and then, when a gust moves the crowns: most of what is heard of a wood at night.
        singers[8] = new Singer { songs = trunks, awake = () => Mathf.Clamp01(1.4f * Wind.Gust(transform.position) * Wind.Force / Wind.Speed), pause = new Vector2(2, 9), rest = new Vector2(40, 130), away = new Vector2(8, 40), most = 3, volume = 0.45f, near = 7, high = 2 };
        // Mornings a woodpecker drums on a dead branch somewhere in the wood, a few bouts and then a long while nothing.
        singers[9] = new Singer { songs = drums, awake = () => Between(6, 11, 1) * (1 - hush), pause = new Vector2(8, 20), rest = new Vector2(150, 420), away = new Vector2(40, 120), most = 3, volume = 0.6f, near = 35, high = 8 };
        foreach (var s in singers) s.wait = Random.Range(2, s.rest.y * 0.4f);
    }

    void Update()
    {
        var here = ear.position;
        float dt = Mathf.Min(Time.deltaTime, 0.1f), level = SoundLevels.Ambience, force = Wind.Force / Wind.Speed, gust = Wind.Gust(here) * force;
        // Walking out of a wood takes a moment; arriving from far away (waking up elsewhere) does not.
        float ease = Time.frameCount < 5 || (here - transform.position).sqrMagnitude > 900 ? 1 : 1 - Mathf.Exp(-1.5f * dt);
        transform.position = here;

        float around = 0;
        for (int i = 0; i < Sides; i++)
        {
            // A source on each side, each with the gust that is there now: a gust is heard coming across the wood.
            var at = here + Quaternion.Euler(0, i * 360f / Sides + 45, 0) * Vector3.forward * Reach;
            dense[i] = Mathf.Lerp(dense[i], woods.Density(at), ease);
            around += dense[i] / Sides;
            float blow = Wind.Gust(at) * force, loud = Mathf.Sqrt(dense[i]) * level;
            soft[i].transform.position = strong[i].transform.position = at + Vector3.up * 7;
            Voices.Run(soft[i], loud * Mathf.Clamp01(0.15f + 0.85f * blow) * 0.9f);
            Voices.Run(strong[i], loud * Mathf.Pow(Mathf.Clamp01((blow - 0.35f) / 0.6f), 1.5f));
        }

        if ((moved -= dt) < 0 || ease == 1)
        {
            moved = 0.5f;
            bare = Bareness(here);
            // The tarn lies in a hollow that the wind goes over; Waterside has it up on the ridge.
            sheltered = Mathf.InverseLerp(130, 70, Vector3.Distance(here, new Vector3(Tarn.Centre.x, Tarn.Level, Tarn.Centre.y)));
            double clock = Save.Clock() - Rain.Late(here); // the rain reaches this place later than the camp
            float before = Appetite.Before(clock);
            (hush, chorus) = (0.95f * before * before, Appetite.After(clock));
        }
        Voices.Run(open, level * (0.15f + 0.75f * gust) * (1 - 0.75f * around) * (1 - 0.6f * bare) * (1 - 0.5f * sheltered));
        high.pitch = 0.92f + 0.16f * gust;
        Voices.Run(high, level * bare * (0.2f + 0.75f * gust) * (1 - 0.5f * around) * (1 - 0.6f * sheltered));

        float shore = Shore(here, out var edge);
        rough = Mathf.Lerp(rough, Wind.Gust(edge) * force, 1 - Mathf.Exp(-0.25f * dt));
        calm.transform.position = waves.transform.position = edge;
        // Close by the water is all along the shore; from afar it is one direction. On the lake it is all around.
        calm.spread = waves.spread = Mathf.Lerp(170, 30, shore / 70);
        float choppy = Mathf.SmoothStep(0, 1, (rough - 0.3f) / 0.5f);
        // In a dead calm the edge hardly stirs, and a fish that rises can be heard.
        float stirs = Mathf.Lerp(0.4f, 1, Mathf.InverseLerp(0.05f, 0.35f, rough));
        Voices.Run(calm, level * stirs * Mathf.Lerp(1, 0.6f, choppy));
        Voices.Run(waves, level * stirs * Mathf.Lerp(0.15f, 1, choppy));
        Wavelets(edge, shore, choppy, stirs * level, dt);
        // Standing in the lake the small waves lap round the legs.
        var feet = here + Vector3.down * 1.55f;
        float deep = WaterLevel.Still(feet) - feet.y;
        shins.transform.position = feet + Vector3.up * Mathf.Max(deep, 0);
        Voices.Run(shins, deep < 0.05f || !float.IsNaN(Brook.Level(feet)) ? 0 : level * stirs * Mathf.Lerp(0.2f, 0.6f, Mathf.InverseLerp(0.05f, 0.5f, deep)) * Mathf.Lerp(0.6f, 1, choppy));

        Insects(here, dt, level);
        Bees(here, dt, level);
        Meadow(here, dt, level);
        foreach (var s in singers) Sing(s, here, edge, shore, dt);
    }

    /// Now and then a wavelet on the stones of the nearest shore, more often and harder in a wind.
    void Wavelets(Vector3 edge, float shore, float choppy, float loud, float dt)
    {
        if (shore > 14 || (lap -= dt) > 0) return;
        lap = Random.Range(1.6f, 3.8f) / Mathf.Lerp(0.6f, 1.5f, choppy);
        var data = ground.terrainData;
        var q = edge - ground.transform.position;
        Vector2 uv = new(q.x / data.size.x, q.z / data.size.z);
        if (pebbleLayer < 0) pebbleLayer = System.Array.FindIndex(data.terrainLayers, l => l.name.Contains("pebble"));
        var paint = data.GetAlphamaps(Mathf.Clamp((int)(uv.x * data.alphamapWidth), 0, data.alphamapWidth - 1), Mathf.Clamp((int)(uv.y * data.alphamapHeight), 0, data.alphamapHeight - 1), 1, 1);
        beach = data.GetSteepness(uv.x, uv.y) > 28 ? 2 : pebbleLayer >= 0 && paint[0, 0, pebbleLayer] > 0.35f ? 1 : 0;
        if (beach == 0) return;
        var at = edge + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(0, 3f);
        Voices.Play(beach == 2 ? slaps : pebbles, at, loud * Mathf.Lerp(0.3f, 0.8f, choppy) * Random.Range(0.6f, 1), 2.5f, Random.Range(0.92f, 1.08f), 0.03f, true);
    }

    /// Late morning to afternoon, in sun and little wind, below the heights and on land: now and then a bee passes a step or two off.
    void Bees(Vector3 here, float dt, float level)
    {
        if ((buzz -= dt) > 0) return;
        buzz = Random.Range(70f, 200f);
        var sky = Weather.Now;
        if (Between(10, 16.5f, 1) < 0.5f || sky.Sun < 0.5f || sky.Rain > 0 || Wind.Force > 5 || here.y > 300 || Landscape.ShoreDistance(here.x, here.z) < 0) return; // not out on the lake
        if (!Lull.Take()) { buzz = Random.Range(4f, 12f); return; }
        var side = Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(1.2f, 3f);
        Voices.Play(bees, here + side + Vector3.up * Random.Range(-0.6f, 0.4f), level * Random.Range(0.25f, 0.45f), 1.5f, Random.Range(0.88f, 1.15f), 0.02f, true);
    }

    /// By day in sun and little wind the grass round about is full of grasshoppers: two groups placed on grass near by, moved on as one walks.
    void Meadow(Vector3 here, float dt, float level)
    {
        var sky = Weather.Now;
        float warm = Between(10.5f, 17.5f, 1) * Mathf.Clamp01((sky.Sun - 0.3f) / 0.4f) * Mathf.Clamp01(1 - 5 * sky.Rain) * Mathf.InverseLerp(6.5f, 4, Wind.Force) * Mathf.InverseLerp(500, 300, here.y) * Mathf.InverseLerp(10, 30, Landscape.ShoreDistance(here.x, here.z)) * level * 0.3f; // meadows, not the shore
        var data = ground.terrainData;
        if (grassLayer < 0) grassLayer = System.Array.FindIndex(data.terrainLayers, l => l.name.Contains("grass"));
        foreach (var s in meadow)
        {
            bool far = (s.transform.position - here).sqrMagnitude > 30 * 30;
            Voices.Run(s, Mathf.MoveTowards(s.volume, far ? 0 : warm, dt * 0.08f));
            if (!far || s.volume > 0 || warm == 0 || grassLayer < 0) continue;
            var at = here + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(6f, 20f);
            var q = at - ground.transform.position;
            var paint = data.GetAlphamaps(Mathf.Clamp((int)(q.x / data.size.x * data.alphamapWidth), 0, data.alphamapWidth - 1), Mathf.Clamp((int)(q.z / data.size.z * data.alphamapHeight), 0, data.alphamapHeight - 1), 1, 1);
            if (paint[0, 0, grassLayer] < 0.4f || Landscape.ShoreDistance(at.x, at.z) < 20) continue; // only in grass away from the water; try again next frame
            at.y = ground.SampleHeight(at) + ground.transform.position.y + 0.2f;
            s.transform.position = at;
        }
    }

    /// 0 down in the valley, 1 on high or exposed ground.
    float Bareness(Vector3 here)
    {
        float below = 0;
        for (int i = 0; i < 8; i++)
        {
            var p = here + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * 130;
            below += Mathf.Max(0, ground.SampleHeight(p) + ground.transform.position.y) / 8;
        }
        return Mathf.Clamp01(Mathf.Max(Mathf.InverseLerp(160, 480, here.y), Mathf.InverseLerp(12, 60, here.y - below)));
    }

    void Insects(Vector3 here, float dt, float level)
    {
        // Too cold for them high up.
        float night = Between(19.5f, 5, 1.5f) * Mathf.InverseLerp(380, 200, here.y) * Mathf.Clamp01(1 - 3 * Weather.Now.Rain) * (1 - 0.6f * hush) * level * 0.3f; // a calm night is under the day by a few dB
        foreach (var s in swarms)
        {
            bool far = (s.transform.position - here).sqrMagnitude > 45 * 45;
            float volume = Mathf.MoveTowards(s.volume, far ? 0 : night, dt * 0.1f);
            Voices.Run(s, volume);
            if (!far || volume > 0 || night == 0) continue;
            if (!woods.Tree(here, 7, 32, out var at))
            {
                at = here + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(8, 30);
                at.y = ground.SampleHeight(at) + ground.transform.position.y;
                if (at.y < 1) continue; // none on the water; try again next frame
            }
            s.transform.position = at + Vector3.up * 0.5f;
        }
    }

    void Sing(Singer s, Vector3 here, Vector3 edge, float shore, float dt)
    {
        float awake = s.awake() * Mathf.Clamp01(1 - 5 * Weather.Now.Rain);
        if (awake <= 0 || (s.wait -= dt * Mathf.Max(awake, 0.15f)) > 0) return;
        bool far = (s.perch - here).sqrMagnitude > s.away.y * s.away.y * 2;
        if (s.left <= 0 || far)
        {
            (s.left, s.wait) = (0, 5); // until a perch is found
            if (s.onLake)
            {
                if (shore > 350) return;
                var out_ = new Vector3(-edge.x, 0, -edge.z).normalized; // the lake lies around the origin
                s.perch = edge + Quaternion.Euler(0, Random.Range(-50, 50), 0) * out_ * Random.Range(s.away.x, s.away.y);
                if (Landscape.ShoreDistance(s.perch.x, s.perch.z) > -10) return;
            }
            else if (woods.Tree(here, s.away.x, s.away.y, out var tree)) s.perch = tree + Vector3.up * (s.high * Random.Range(0.6f, 1.2f));
            else return;
            // A bout is one rare sound: it begins only when Lull allows; the songs within it follow on their own. Asked last, or a singer without a perch would use up the turn of all others.
            // As the rain clears the songbirds all sing at once and wait for no turn, only for a fish at the bait.
            if (chorus > 0.5f && s.songs == birds ? Lull.Busy : !Lull.Take()) { s.wait = Random.Range(3f, 8f); return; }
            s.left = Random.Range(2, s.most + 1);
        }
        Voices.Play(s.songs, s.perch, s.volume * Random.Range(0.7f, 1), s.near, 1, 0.03f, ambience: true);
        Lull.Still();
        s.left--;
        var gap = s.left > 0 ? s.pause : s.rest;
        s.wait = Random.Range(gap.x, gap.y);
    }
}
