using System;
using System.Collections.Generic;
using UnityEngine;

public enum Place { Camp, Bay, Pass, Pond, Shelter, Wall, Summit }

/// Remembers for this session which places the player has reached.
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

    /// Raised once per place, the first time the player comes near.
    public static event Action<Place> Found;
    /// Where to wake: the camp the player was at last.
    public static Pose LastCamp { get; private set; }
    static readonly HashSet<Place> found = new();
    public static bool Has(Place place) => found.Contains(place);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { found.Clear(); Found = null; LastCamp = default; }

    void Awake() => LastCamp = new Pose(player.position, player.rotation);

    void Update()
    {
        foreach (var s in spots)
        {
            if ((player.position - s.at).sqrMagnitude > s.reach * s.reach) continue;
            if (s.camp) LastCamp = s.wake;
            if (found.Add(s.place)) Found?.Invoke(s.place);
        }
    }
}
