using NUnit.Framework;
using UnityEngine;

public class TrailTests
{
    /// A bay from x -40 to 40, open to the north; the path goes round its southern end, and another one leaves it there.
    static Trails Bay() => new(new[]
    {
        System.Array.ConvertAll(new[] { (-100, 0), (-80, -10), (-60, -30), (-40, -50), (-20, -60), (0, -60), (20, -60), (40, -50), (60, -30), (80, -10), (100, 0) }, p => new Vector2(p.Item1, p.Item2)),
        System.Array.ConvertAll(new[] { (0, -64), (0, -90), (0, -120), (0, -150) }, p => new Vector2(p.Item1, p.Item2)),
    }, p => Mathf.Abs(p.x) < 40 && p.y > -45, p => true);

    [Test]
    public void TheMarkLeadsRoundTheBayAndNotThroughIt()
    {
        var net = Bay();
        var way = net.To(new Vector2(102, 0));
        var here = new Vector2(-101, 0);
        Assert.That(net.From(way, here), Is.EqualTo(0));
        Assert.That(net.Metres(way, 0, here), Is.InRange(225, 250));
        var lead = net.Ahead(way, 0, here);
        Assert.That((lead - here).magnitude, Is.InRange(30, 46));
        Assert.That(lead.y, Is.LessThan(-15), "along the path, not towards the goal");
        // From every step of the way the next lies ahead on dry ground, until the goal itself is the mark.
        for (int i = 0; i < 60 && (here - way.goal).magnitude > 2; i++) { lead = net.From(way, here) is >= 0 and int from ? net.Ahead(way, from, here) : way.goal; here = Vector2.MoveTowards(here, lead, 5); Assert.That(Mathf.Abs(here.x) < 40 && here.y > -45, Is.False, $"in the water at {here}"); }
        Assert.That((here - way.goal).magnitude, Is.LessThan(2));
    }

    [Test]
    public void OnePathLeadsIntoAnotherAndNoneOntoTheLake()
    {
        var net = Bay();
        var way = net.To(new Vector2(0, -152));
        Assert.That(net.Metres(way, net.From(way, new Vector2(100, 0)).Value, new Vector2(100, 0)), Is.InRange(200, 225));
        Assert.That(net.From(net.To(new Vector2(0, 200)), new Vector2(-100, 0)), Is.Null, "an island is not reached on foot");
        Assert.That(net.From(net.To(new Vector2(-140, 0)), new Vector2(-110, 0)), Is.EqualTo(-1), "straight, where no path is nearer");
    }
}
