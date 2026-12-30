using UnityEngine;

/// What the hands feel, sent to the pad: the float, the fish and the line first, then oars, axe, rock and falls. Put on the player by Rumble.
[DefaultExecutionOrder(100)] // after the Angler has moved the line
public class Feel : MonoBehaviour
{
    Angler angler;
    FishingSim sim;
    ClimbSim climbing; // made in the Climber's own Start
    Climber climber;
    Chopper chopper;
    Falls falls;
    Boat boat;
    bool stuck, taut;
    float sinking = -1; // seconds until the anchor stone touches bottom

    void Start()
    {
        angler = GetComponent<Angler>();
        climber = GetComponent<Climber>();
        chopper = GetComponent<Chopper>();
        falls = GetComponent<Falls>();
        if (angler) angler.Did += Did;
        if (chopper)
        {
            chopper.Split += () => Rumble.Kick(Kick.Split);
            chopper.Stuck += blow => Rumble.Kick(Kick.Wedged, 0.5f + 0.5f * blow);
            chopper.Missed += () => Rumble.Kick(Kick.Missed);
        }
        if (falls)
        {
            falls.Landed += metres => Rumble.Kick(Kick.Fall, Mathf.InverseLerp(0, ClimbSim.DeadlyDrop, metres));
            falls.Died += () => Rumble.Kick(Kick.Death);
        }
    }

    void Did(TackleSound what, Vector3 at)
    {
        switch (what)
        {
            case TackleSound.Bump: Rumble.Kick(angler.SoftTake ? Kick.Soft : Kick.Bump); break; // a nudge, the spoon on the bed, or a soft take
            case TackleSound.Take: if (angler.Jigging) Rumble.Kick(Kick.Tick); else Rumble.Kick(Kick.Knock, Mathf.Lerp(0.6f, 1, angler.Kilograms)); break;
            case TackleSound.Strip: if (angler.FlyCast.Casting && (angler.FlyCast.Back || angler.Ahead)) Rumble.Kick(Kick.Taut, angler.FlyCast.Back ? 0.5f : 0.3f); break; // the line straight out behind: time to come forward, felt while rod and line are out of sight
        }
    }

    void Climbed(ClimbEvent e, Vector3 at, float strength)
    {
        switch (e)
        {
            case ClimbEvent.Grab: Rumble.Kick(Kick.Grab, 0.6f + 0.4f * strength); break;
            case ClimbEvent.Step: Rumble.Kick(Kick.Grab, 0.4f); break;
            case ClimbEvent.Slip: Rumble.Kick(Kick.Slip, strength); break;
            case ClimbEvent.PitonStrike: Rumble.Kick(Kick.Hammer); break;
            case ClimbEvent.PitonRipped: Rumble.Kick(Kick.Snap); break;
            case ClimbEvent.RopeCaught: Rumble.Kick(Kick.Fall, 0.8f); break;
            case ClimbEvent.Bump: Rumble.Kick(Kick.Knocked, strength / 4); break;
        }
    }

    void Fished(FishingEvent e)
    {
        switch (e)
        {
            case FishingEvent.Nibble: Rumble.Kick(Kick.Nibble); break;
            case FishingEvent.Take: Rumble.Kick(Kick.Take); break;
            case FishingEvent.Hooked: Rumble.Kick(Kick.Strike, Mathf.Lerp(0.6f, 1, angler.Kilograms / 2)); break;
            case FishingEvent.Leapt: case FishingEvent.FellBack: Rumble.Kick(Kick.Leap); break;
            case FishingEvent.LineBroke: Rumble.Kick(Kick.Snap); break;
            case FishingEvent.Landed: Rumble.Kick(Kick.Landed, Mathf.Lerp(0.5f, 1, angler.Kilograms / 2)); break;
        }
    }

    void Rowed(Vector3 at, float hard) => Rumble.Kick(Kick.Oar, hard);

    Vector3? anchored;

    /// The stone sinks for a moment and knocks on the ground; later the rope comes tight as the boat drifts back on it.
    void Anchor()
    {
        var sim = boat ? boat.Sim : null;
        var at = sim?.Anchor;
        if (at != anchored)
        {
            if (at is { } stone && anchored == null) (sinking, taut) = (Mathf.Clamp((sim.Bow.y - stone.y) / 1.5f, 0.4f, 6), true); // when its knock is heard (AnchorSounds); laid out slack
            anchored = at;
        }
        if (at is not { } down) { sinking = -1; return; }
        if (sinking >= 0 && (sinking -= Time.deltaTime) < 0) Rumble.Kick(Kick.Bottom);
        float slack = sim.Rope - Vector3.Distance(sim.Bow, down);
        if (taut != Buzz.Taut(taut, slack) && (taut = !taut)) Rumble.Kick(Kick.Taut);
    }

    void Update()
    {
        if (climber && climber.Sim != climbing)
        {
            if (climbing != null) climbing.Happened -= Climbed;
            if ((climbing = climber.Sim) != null) climbing.Happened += Climbed;
        }
        if (Rower.Under != boat)
        {
            if (boat) boat.Dipped -= Rowed;
            if (boat = Rower.Under) boat.Dipped += Rowed;
        }
        Anchor();
        if (!angler || !Rumble.On) return;
        if (angler.Sim != sim)
        {
            if (sim != null) sim.Happened -= Fished;
            if ((sim = angler.Sim) != null) sim.Happened += Fished;
            stuck = false;
        }
        if (sim == null || !angler.enabled) return;
        if (sim.Stuck != stuck)
        {
            if (!sim.LineBroken) Rumble.Kick((stuck = sim.Stuck) ? Kick.Snag : Kick.Freed);
            stuck = sim.Stuck;
        }
        float load = sim.BreakingLoad > 0 ? sim.Tension / sim.BreakingLoad : 0, t = Time.time;
        var felt = Buzz.Warning(Mathf.Max(load, 0.8f + 0.2f * sim.Worn), t); // from the first twist of the line on, growing
        if (sim.Fish == FishState.Hooked && angler.Who is { } who)
            felt = Buzz.Mix(Buzz.Mix(felt, Buzz.Fight(load, t, angler.Kilograms, who.nature.wriggle, who.nature.hugs, who.nature.pace, angler.Nod)), Buzz.Mix(Buzz.Cut(angler.Cutting), Buzz.Drag(angler.Giving)));
        else if (stuck) felt = Buzz.Mix(felt, new Vector2(0.5f * load, 0));
        Rumble.Hold(felt);
    }
}
