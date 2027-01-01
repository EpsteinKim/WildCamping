using System.Linq;
using UnityEngine;

/// The place on the bank before the camp where the casting hoop is thrown at (HoopAfloat) and off which the old float drifts (Adrift): dry feet, open water without weed for 27 m, no boat in the way. The nearest to the fire.
public static class Bankside
{
    public static float Height(Terrain ground, Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;

    public static bool Find(Camper camper, out Vector3 stand, out Vector3 over)
    {
        (stand, over) = (default, default);
        if (!camper || !camper.ground || !camper.fire) return false;
        var ground = camper.ground;
        var fire = camper.fire.transform.position;
        var boats = Object.FindObjectsByType<CampSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(s => s.kind is CampSpot.Kind.Boat or CampSpot.Kind.Trade or CampSpot.Kind.Rod).Select(s => s.transform.position).ToArray();
        for (float r = 4; r < 90; r += 1.5f)
            for (int i = 0; i < 48; i++)
            {
                var p = fire + Quaternion.Euler(0, i * 7.5f, 0) * Vector3.forward * r;
                float h = Height(ground, p);
                if (h is < 0.12f or > 0.7f) continue;
                for (int k = 0; k < 24; k++)
                {
                    var way = Quaternion.Euler(0, k * 15, 0) * Vector3.forward;
                    if (!Clear(ground, p, way, boats)) continue;
                    (stand, over) = (new Vector3(p.x, h, p.z), way);
                    return true;
                }
            }
        return false;
    }

    static bool Clear(Terrain ground, Vector3 p, Vector3 way, Vector3[] boats)
    {
        if (Height(ground, p + way * 3) > -0.05f) return false;
        for (float far = 9; far <= 27; far += 3) if (!Free(ground, p + way * far)) return false;
        foreach (var b in boats)
        {
            var to = Vector3.ProjectOnPlane(b - p, Vector3.up);
            if ((to - way * Mathf.Clamp(Vector3.Dot(to, way), 0, 27)).sqrMagnitude < 5 * 5) return false;
        }
        for (int turn = -40; turn <= 40; turn += 20) if (Physics.Raycast(new Vector3(p.x, Height(ground, p) + 1.5f, p.z), Quaternion.Euler(0, turn, 0) * way, turn == 0 ? 25 : 8)) return false;
        return true;
    }

    public static bool Free(Terrain ground, Vector3 p) => Height(ground, p) < -0.45f && Shallows.At(p) is { weeds: < 0.35f, timber: < 0.5f };

    /// Where the rig of any rod is while it lies on water, or null.
    public static Vector3? Rig(Angler angler) =>
        !angler || !angler.isActiveAndEnabled || angler.Sim == null ? null : angler.Way == Tackle.Fly ? angler.LineOut && angler.Loop is { } line ? line.Fly : null : angler.InWater ? angler.Sim.FloatPosition : null;
}
