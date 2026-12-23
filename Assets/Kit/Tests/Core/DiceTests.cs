using System.Linq;
using Kit;
using NUnit.Framework;

public class DiceTests
{
    [Test]
    public void TheSameSeedThrowsTheSameNumbers()
    {
        var first = new Dice(7);
        var second = new Dice(7);

        Assert.That(Enumerable.Range(0, 50).Select(_ => first.Next()), Is.EqualTo(Enumerable.Range(0, 50).Select(_ => second.Next())));
    }

    [Test]
    public void NumbersStayBelowOneAndSpreadOut()
    {
        var dice = new Dice(0);
        var throws = Enumerable.Range(0, 10000).Select(_ => dice.Next()).ToArray();

        Assert.That(throws.Min(), Is.InRange(0f, 0.01f));
        Assert.That(throws.Max(), Is.InRange(0.99f, 0.9999999f));
        Assert.That(throws.Average(), Is.EqualTo(0.5f).Within(0.02f));
    }

    [Test]
    public void PickReachesEveryIndexAndNoOther()
    {
        var dice = new Dice(3);

        Assert.That(Enumerable.Range(0, 500).Select(_ => dice.Pick(4)).Distinct().OrderBy(i => i), Is.EqualTo(new[] { 0, 1, 2, 3 }));
    }
}
