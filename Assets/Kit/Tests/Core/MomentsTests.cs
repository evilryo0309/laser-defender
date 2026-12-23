using System.Linq;
using Kit;
using NUnit.Framework;

public class MomentsTests
{
    [Test]
    public void AMomentAgesAndIsThenForgotten()
    {
        var moments = new Moments<string>(keepFor: 1f);
        moments.Add("hit");
        moments.Tick(0.6f);
        moments.Add("down");
        moments.Tick(0.3f);

        Assert.That(moments.All.Select(m => m.What), Is.EqualTo(new[] { "hit", "down" }));
        Assert.That(moments.All[0].Age, Is.EqualTo(0.9f).Within(1e-5f));

        moments.Tick(0.3f);
        Assert.That(moments.All.Select(m => m.What), Is.EqualTo(new[] { "down" }));
    }

    [Test]
    public void EveryMomentGetsItsOwnNumber()
    {
        var moments = new Moments<string>(keepFor: 1f);
        moments.Add("a");
        moments.Tick(2f);
        moments.Add("b");
        moments.Add("c");

        Assert.That(moments.All.Select(m => m.Number), Is.EqualTo(new[] { 1, 2 }));
    }
}
