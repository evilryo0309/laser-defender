using Kit;
using NUnit.Framework;

public class CurveTests
{
    [Test]
    public void OutRushesThenSettles()
    {
        // Points on cubic-bezier(0.16, 1, 0.3, 1).
        Assert.That(Curve.Out(0f), Is.EqualTo(0f));
        Assert.That(Curve.Out(0.25f), Is.EqualTo(0.8256f).Within(0.001f));
        Assert.That(Curve.Out(0.5f), Is.EqualTo(0.9718f).Within(0.001f));
        Assert.That(Curve.Out(1f), Is.EqualTo(1f));
    }

    [Test]
    public void IrisStartsSlowThenOpensFast()
    {
        // Points on cubic-bezier(0.65, 0, 0.2, 1).
        Assert.That(Curve.Iris(0f), Is.EqualTo(0f));
        Assert.That(Curve.Iris(0.25f), Is.EqualTo(0.0788f).Within(0.001f));
        Assert.That(Curve.Iris(0.5f), Is.EqualTo(0.6752f).Within(0.001f));
        Assert.That(Curve.Iris(1f), Is.EqualTo(1f));
    }

    [Test]
    public void CurvesHoldTheirEndsOutsideTheirRange()
    {
        Assert.That(Curve.Out(-3f), Is.EqualTo(0f));
        Assert.That(Curve.Out(7f), Is.EqualTo(1f));
        Assert.That(Curve.Seg(5f, 1f, 3f), Is.EqualTo(1f));
        Assert.That(Curve.Seg(2f, 1f, 3f), Is.EqualTo(0.5f));
        Assert.That(Curve.Seg(0f, 1f, 3f), Is.EqualTo(0f));
    }
}
