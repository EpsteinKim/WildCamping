using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum Place { Camp, Bay, Pass, Pond, Shelter, Wall, Summit }

/// Remembers which places the player has reached.
public class Places : MonoBehaviour
{
    [Serializable]
    public struct Spot
    {
        public Place place;
        public Vector3 at;
        public float reach;
        public bool camp;
        public Pose wake;
    }

    public Spot[] spots;
    public Transform player;
    public UnityEngine.Rendering.HighDefinition.WaterSurface pond;

    /// Raised once per place, the first time the player comes near.
    public static event Action<Place> Found;
    /// Where to wake: the camp the player was at last.
    public static Pose LastCamp { get; private set; }
    static readonly HashSet<Place> found = new();
    public static bool Has(Place place) => found.Contains(place);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { found.Clear(); Found = null; LastCamp = default; }

    Place? resting;

    void Awake() => LastCamp = new Pose(player.position, player.rotation);

    void Start() => Save.Part("places", () => found.Select(p => (int)p).ToList(), list => { found.Clear(); foreach (int p in list) found.Add((Place)p); });

    void Update()
    {
        // A second water surface doubles what water costs, wherever one looks.
        if (pond) pond.enabled = (player.position - pond.transform.position).sqrMagnitude < 450 * 450;
        foreach (var s in spots)
        {
            if ((player.position - s.at).sqrMagnitude > s.reach * s.reach) continue;
            if (s.camp && resting != s.place)
            {
                LastCamp = s.wake;
                // Coming to another camp is a rest: wake here from now on. The first camp saves when the player sits down.
                if (resting != null || s.place != Place.Camp) Frame.RestHere();
                resting = s.place;
            }
            if (!found.Add(s.place)) continue;
            Found?.Invoke(s.place);
            if (s.place is Place.Pass or Place.Pond or Place.Summit && Music.Now) Music.Now.Ask(Mood.View);
        }
    }
}
