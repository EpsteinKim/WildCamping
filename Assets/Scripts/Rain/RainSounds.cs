using UnityEngine;

/// Rain as it sounds where the player stands: on the lake, in the trees, on stone, on the tarp, on the hut. Thunder only from far away.
public class RainSounds : MonoBehaviour
{
    public Terrain ground;
    public AudioClip open, leaves, stone, water, tarp, roof, drip;
    /// After rain on rock the water runs off in little runnels for a while.
    public AudioClip runnel;
    public AudioClip[] thunder, drops;
    /// A single drop on still water: what drops/plops onto the lake or the brook instead of a leaf.
    public AudioClip[] plinks;
    public Transform tent, hut;

    AudioSource field, crowns, hard, lake, cloth, boards, late, planks, running;
    Transform ear;
    Woods woods;
    float dense, rock, look, storm = 90;
    static float hold, ducked = 1;

    /// A bite or a strike was heard: the rain steps back by 5 dB for a moment so it comes through, as an angler's ear picks it out of the rain.
    public static void Duck() => hold = 0.8f;

    void Start()
    {
        ear = Camera.main.transform;
        woods = Woods.On(ground);
        field = Voices.Source("Rain", transform, open, 0);
        crowns = Voices.Source("Rain in the trees", transform, leaves, 0);
        hard = Voices.Source("Rain on stone", transform, stone, 0);
        late = Voices.Source("Dripping", transform, drip, 0);
        lake = Voices.Source("Rain on water", transform, water, 9);
        cloth = Voices.Source("Rain on the tarp", transform, tarp, 1.6f);
        boards = Voices.Source("Rain on the roof", transform, roof, 2.2f);
        planks = Voices.Source("Rain on the boat", transform, roof, 1.5f); // the boards of a boat drum as a roof does
        running = Voices.Source("Runnels on rock", transform, runnel, 0);
        running.pitch = 1.45f; // thinner water than the brook's
        running.spread = 140;
        cloth.transform.position = tent.position + Vector3.up * 1.2f;
        if (hut) boards.transform.position = hut.position + Vector3.up * 2.6f;
        foreach (var s in new[] { cloth, boards }) s.spread = 120;
    }

    void Update()
    {
        var sky = Weather.Now;
        var here = ear.position;
        float dt = Mathf.Min(Time.deltaTime, 0.1f), level = SoundLevels.Ambience;
        // Twice the rain is not twice as loud.
        // Down in a tenth of a second, back over one and a half.
        hold -= dt;
        ducked = Mathf.MoveTowards(ducked, hold > 0 ? 0.56f : 1, dt * (hold > 0 ? 4.4f : 0.3f));
        level *= ducked;
        float rain = Mathf.Sqrt(sky.Rain) * level, under = Rain.Shelter;
        // Rock sheds its water at once: when the rain has stopped and the ground is still wet, runnels trickle all round on stony ground.
        Voices.Run(running, rock < 0.05f ? 0 : level * 0.3f * Mathf.Clamp01(rock) * Mathf.InverseLerp(0.2f, 0.8f, sky.Wet) * Mathf.Clamp01(1 - 5 * sky.Rain));
        if ((look -= dt) < 0 && (rain > 0 || sky.Drip > 0.01f || sky.Wet > 0.2f))
        {
            look = 0.4f;
            var data = ground.terrainData;
            var q = here - ground.transform.position;
            dense = Mathf.MoveTowards(dense, woods.Density(here), 0.15f);
            rock = Mathf.MoveTowards(rock, Mathf.InverseLerp(26, 42, data.GetSteepness(q.x / data.size.x, q.z / data.size.z)) + Mathf.InverseLerp(560, 760, here.y), 0.15f);
            float metres = Ambience.Shore(here, out var edge);
            var toPond = new Vector3(Sites.Pond.x, Sites.PondLevel, Sites.Pond.y);
            bool pond = (here - toPond).sqrMagnitude < 120 * 120;
            // Out on the lake the rain falls on water all round, not at some far shore.
            bool afloat = Landscape.ShoreDistance(here.x, here.z) < 0;
            lake.transform.position = afloat ? here : pond ? Vector3.MoveTowards(toPond, here, 12) : edge;
            lake.spread = afloat ? 180 : Mathf.Lerp(170, 40, metres / 60);
        }
        float outside = 1 - 0.45f * (Rain.Above == Rain.Roof.None ? 0 : under);
        Voices.Run(field, rain * 0.55f * outside * (1 - 0.6f * dense) * (1 - 0.6f * rock));
        Voices.Run(crowns, rain * 0.75f * outside * Mathf.Sqrt(dense));
        Voices.Run(hard, rain * 0.5f * outside * Mathf.Clamp01(rock));
        Voices.Run(lake, rain * 0.9f * outside);
        Voices.Run(cloth, rain * 0.85f);
        Voices.Run(boards, rain * 0.9f);
        if (Rower.Under) planks.transform.position = Rower.Under.transform.position;
        Voices.Run(planks, Rower.Under ? rain * 0.55f : 0);
        Voices.Run(late, level * 0.7f * sky.Drip * dense * outside * (1 - 0.6f * sky.Rain));

        // The first heavy drops before it begins, one here and one there, and the last ones out of the trees.
        double now = Save.Clock() - Rain.Late(here); // the rain reaches this place later than the camp
        var spell = Weather.Near(now);
        float until = spell.Comes && spell.Strength > 0 ? (float)(spell.Start - now) : 9;
        float often = until is > 0 and < 0.16f ? 5 * Mathf.InverseLerp(0.16f, 0, until) : 2.5f * sky.Drip * dense * Mathf.Clamp01(1 - 4 * sky.Rain);
        if (Random.value < often * outside * dt)
        {
            var at = here + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(1.2f, 7) + Vector3.down * 1.1f;
            float wet = WaterLevel.Still(at), bed = ground.SampleHeight(at) + ground.transform.position.y;
            Voices.Play(bed < wet - 0.05f ? plinks : drops, bed < wet - 0.05f ? new Vector3(at.x, wet, at.z) : at, Mathf.Lerp(0.08f, 0.5f, Random.value * Random.value), 1.5f, 1, 0.2f, true);
        }

        // Now and then in steady rain, with minutes between, always far off.
        if (sky.Rain < 0.75f) return;
        if ((storm -= dt) > 0) return;
        storm = Random.Range(110, 320);
        var way = Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward;
        Voices.Play(thunder, here + way * 60, Random.Range(0.25f, 0.55f), 60, 0.9f, 0.08f, true);
    }
}
