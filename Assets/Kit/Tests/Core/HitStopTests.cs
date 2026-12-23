using Kit;
using NUnit.Framework;

public class HitStopTests
{
    [Test]
    public void TheWorldHoldsStillThenMovesOn()
    {
        var stop = new HitStop();
        stop.Hold(0.08f);

        Assert.That(stop.Pass(0.05f), Is.EqualTo(0f));
        Assert.That(stop.Pass(0.05f), Is.EqualTo(0.02f).Within(1e-5f));
        Assert.That(stop.Pass(0.05f), Is.EqualTo(0.05f));
    }

    [Test]
    public void TwoHitsAtOnceHoldForTheLongerOne()
    {
        var stop = new HitStop();
        stop.Hold(0.08f);
        stop.Hold(0.03f);

        Assert.That(stop.Pass(0.08f), Is.EqualTo(0f).Within(1e-5f));
        Assert.That(stop.Pass(0.02f), Is.EqualTo(0.02f).Within(1e-5f));
    }
}
