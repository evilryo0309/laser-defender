using Kit;
using NUnit.Framework;

public class ZoneTests
{
    private static readonly Zone Middle = new Zone(100f, 50f, 40f, 20f);

    [TestCase(100f, 50f, true)]
    [TestCase(81f, 41f, true)]
    [TestCase(79f, 50f, false)]
    [TestCase(100f, 61f, false)]
    public void AZoneHoldsThePointsInsideIt(float x, float y, bool inside) => Assert.That(Middle.Holds(x, y), Is.EqualTo(inside));

    [TestCase(130f, 50f, true)]
    [TestCase(141f, 50f, false)]
    [TestCase(100f, 71f, false)]
    public void TwoZonesMeetWhenTheyShareSpace(float x, float y, bool meet) =>
        Assert.That(Middle.Meets(new Zone(x, y, 40f, 20f)), Is.EqualTo(meet));
}
