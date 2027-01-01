using UnityEngine;

/// Gathering, the pot, the flask, sleeping, chopping and the lantern, from the events of the Chores.
/// There are no recordings of boiling, pouring and chopping yet; the nearest ones stand in at another pitch.
public class ChoreSounds : MonoBehaviour
{
    public GameObject player;
    public AudioClip bubbling, hiss, thread;
    Lantern lantern;
    AudioSource burning, winding;
    Tying tying;
    public AudioClip[] leaves, needles, snaps, picks, knocks, plops, pours, sips, cloths, clicks, rustles;

    AudioSource pot;
    Transform eye;
    Pot kettle;
    float boil, boilNow;

    Vector3 Hand => eye.position + eye.forward * 0.5f + Vector3.down * 0.2f;
    void Near(AudioClip[] takes, float volume, float pitch = 1) => Voices.Play(takes, Hand, volume, 1.2f, pitch, 0.07f);

    void Start()
    {
        eye = player.GetComponentInChildren<Camera>().transform;
        pot = Voices.Source("Boiling", transform, bubbling, 1.2f);

        var forage = player.GetComponent<Forage>();
        forage.Touched += (food, at) => Voices.Play(food == Food.Mushroom ? needles : food is Food.Twigs or Food.Resin ? snaps : food == Food.Caddis ? pours : food == Food.Worm ? knocks : leaves, at, 0.45f, 1.2f, food == Food.Mushroom ? 1.2f : 1.35f, 0.1f);
        forage.Picked += (food, at) => Near(cloths, 0.25f, 1.5f);
        var pouch = player.GetComponent<Pouch>();
        pouch.Opened += open => Near(cloths, 0.3f, open ? 1.4f : 1.2f);
        pouch.Ate += _ => Near(sips, 0.25f, 1.3f);
        if (!player.TryGetComponent<Nibbling>(out var nibbling)) nibbling = player.gameObject.AddComponent<Nibbling>(); // as Pouch has it, whichever comes first
        nibbling.Bit += () => Near(snaps, 0.12f, 0.8f);

        var k = player.GetComponent<Kettle>();
        kettle = k.pot;
        kettle.Bubbling += level => boil = level;
        k.Took += () => Near(clicks, 0.5f, 0.8f);
        k.SetDown += () => Near(clicks, 0.6f, 0.65f);
        k.Notched += () => Near(picks, 0.4f, 1.3f);
        k.Filled += () => { Near(pours, 0.7f, 0.8f); Near(plops, 0.5f, 0.8f); };
        k.Poured += () => Near(pours, 0.6f, 1.1f);
        k.Dropped += () => Voices.Play(plops, kettle.transform.position, 0.45f, 1.5f, 1.2f, 0.1f);
        k.Stirred += () => Voices.Play(picks, kettle.transform.position, 0.12f, 1.2f, 1.7f, 0.12f);
        k.Ladled += () => Near(plops, 0.35f, 1.4f);
        k.Sipped += () => Near(sips, 0.2f, 0.8f);

        var f = player.GetComponent<Flask>();
        f.Took += () => Near(clicks, 0.4f, 1.1f);
        f.Opened += () => Near(clicks, 0.35f, 1.5f);
        f.PutAway += () => Near(clicks, 0.3f, 1.3f);
        f.Filled += () => Near(plops, 0.4f, 0.9f);
        f.Poured += () => Near(pours, 0.3f, 1.6f);
        f.Sipped += () => Near(sips, 0.15f, 0.7f);

        var s = player.GetComponent<Sleeper>();
        s.Lay += down => Near(rustles, 0.5f, down ? 0.9f : 1.1f);

        var c = player.GetComponent<Chopper>();
        c.Set += () => Near(knocks, 0.35f, 1.1f);
        c.Stuck += blow => Near(knocks, 0.5f + 0.4f * blow, 1.25f);
        c.Missed += () => Near(knocks, 0.6f, 0.8f);
        c.Split += () => { Near(knocks, 1, 1.05f); Near(snaps, 0.7f, 0.6f); };
        c.Stacked += () => Voices.Play(knocks, c.woodpile.position, 0.5f, 2, 1, 0.1f);

        if (!player.TryGetComponent<CampWeather>(out var weather)) weather = player.gameObject.AddComponent<CampWeather>(); // as the stool
        weather.Moved += () => Near(cloths, 0.45f, 0.75f);
        if (!player.TryGetComponent<Stool>(out var stool)) stool = player.gameObject.AddComponent<Stool>(); // as Camper has it, whichever comes first
        stool.Took += () => Near(knocks, 0.3f, 1.2f);
        stool.SetDown += () => Near(knocks, 0.45f, 0.8f);

        var l = player.GetComponent<Lantern>();
        l.Took += () => Near(clicks, 0.4f, 1.2f);
        l.SetDown += () => Near(clicks, 0.45f, 0.9f);
        l.Lit += on => Near(clicks, 0.3f, on ? 1.7f : 1.5f);
        (lantern, burning) = (l, Voices.Source("Lantern", l.lantern, hiss, 0.5f));
        // Fly tying: the thread whirring off the bobbin round the shank, and a snip when it is done.
        if (player.TryGetComponent(out tying))
        {
            winding = Voices.Source("Thread on the hook", eye, thread, 0.4f);
            winding.transform.localPosition = new Vector3(-0.07f, -0.05f, 0.35f);
            // Gear mended by the fire: cloth over the glass, a feather or the fingers over the spool.
            if (player.TryGetComponent<Making>(out var making))
            {
                making.Stroked += glass => Near(cloths, glass ? 0.3f : 0.2f, glass ? 1.25f : 1.8f);
                making.Ended += () => Near(clicks, 0.3f, 1.6f);
                making.Laid += () => Near(knocks, 0.45f, 0.75f);
            }
            // Whittling: the knife scraping off a shaving, the fingers rubbing the paint on, and the snap of the finished lure's hook.
            if (player.TryGetComponent<Whittling>(out var whittling))
            {
                whittling.Stroked += knife => Near(cloths, knife ? 0.35f : 0.2f, knife ? 0.8f : 1.5f);
                whittling.Ended += made => Near(clicks, made ? 0.35f : 0.25f, made ? 1.9f : 1.2f);
            }
            tying.Ended += made => Near(clicks, made ? 0.35f : 0.25f, made ? 2.2f : 1.4f);
        }
    }

    void Update()
    {
        if (lantern) Voices.Run(burning, lantern.flame.enabled ? SoundLevels.Effects * 0.5f : 0);
        if (tying) Voices.Run(winding, tying.Winding ? SoundLevels.Effects * 0.45f : 0);
        boilNow = Mathf.Lerp(boilNow, boil, 1 - Mathf.Exp(-2 * Time.deltaTime));
        pot.transform.position = kettle.transform.position;
        pot.pitch = Mathf.Lerp(0.42f, 0.6f, boilNow);
        Voices.Run(pot, boilNow < 0.02f ? 0 : SoundLevels.Effects * Mathf.Lerp(0.08f, 0.55f, boilNow));
    }
}
