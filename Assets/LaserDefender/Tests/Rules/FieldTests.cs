using Kit;
using LaserDefender;
using NUnit.Framework;

public class FieldTests
{
    [Test]
    public void ADesktopWindowGetsTheWideField()
    {
        var field = Field.Fit(1920, 1080);

        Assert.That(field.Tall, Is.False);
        Assert.That(field.Width, Is.EqualTo(960f));
        Assert.That(field.Height, Is.EqualTo(540f));
    }

    [Test]
    public void APhoneGetsTheTallField()
    {
        var field = Field.Fit(390, 844);

        Assert.That(field.Tall, Is.True);
        Assert.That(field.Width, Is.EqualTo(390f));
        Assert.That(field.Height, Is.EqualTo(844f));
    }

    [Test]
    public void AShorterPhoneGetsAWiderFieldSoTheWaveKeepsItsDistance()
    {
        var field = Field.Fit(390, 664);

        Assert.That(field.Height, Is.EqualTo(760f));
        Assert.That(field.Width / field.Height, Is.EqualTo(390f / 664f).Within(1e-4f));
        // The planet keeps its shape, so the ship drops as much at the edge as on the longer phone.
        Assert.That((field.ShipY(0f) - field.ShipLine) / field.Width, Is.EqualTo((Fight.Tall.ShipY(0f) - Fight.Tall.ShipLine) / 390f).Within(1e-4f));
    }

    [TestCase(844, 390)]
    [TestCase(844, 346)]
    [TestCase(844, 296)]
    [TestCase(667, 331)]
    [TestCase(932, 386)]
    public void APhoneHeldSidewaysIsNotDrawnSmall(int width, int height)
    {
        var field = Field.Fit(width, height);

        Assert.That(field.Tall, Is.False);
        Assert.That(View.Fit(width, height, field.Width, field.Height).Scale, Is.GreaterThanOrEqualTo(0.9f));
    }

    [TestCase(1440, 900, false)]
    [TestCase(1024, 600, false)]
    [TestCase(844, 346, true)]
    [TestCase(390, 844, false)]
    public void OnlyAScreenOfLittleHeightGetsTheLowField(int width, int height, bool low) =>
        Assert.That(Field.Fit(width, height).Low, Is.EqualTo(low));

    [Test]
    public void TheShipStaysOnTheScreenAtTheEndsOfTheLowField([Values(296, 346, 390)] int height)
    {
        var field = Field.Fit(844, height);

        Assert.That(field.ShipY(field.ShipMin) + 20f, Is.LessThan(field.Height));
    }

    [TestCase(100, 1000)]
    [TestCase(3000, 400)]
    [TestCase(500, 500)]
    [TestCase(501, 500)]
    [TestCase(320, 460)]
    public void OddWindowsKeepAPlayableSize(int width, int height)
    {
        var field = Field.Fit(width, height);

        Assert.That(field.Width, Is.InRange(390f, 1200f));
        Assert.That(field.Height, Is.InRange(320f, 844f));
    }

    [Test]
    public void TheShipRidesTheCurveOfThePlanet()
    {
        var field = Field.Fit(1920, 1080);

        Assert.That(field.ShipY(480f), Is.EqualTo(408f));
        // 450 to the side on a circle of radius 1250: 1250 - sqrt(1250^2 - 450^2) = 83.8.
        Assert.That(field.ShipY(930f), Is.EqualTo(491.8f).Within(0.1f));
        Assert.That(field.ShipY(30f), Is.EqualTo(491.8f).Within(0.1f));
    }
}
