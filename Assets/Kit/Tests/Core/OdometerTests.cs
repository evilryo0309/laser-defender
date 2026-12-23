using System.Linq;
using Kit;
using NUnit.Framework;

public class OdometerTests
{
    [Test]
    public void ItRollsFromTheNumberOnShowToTheNewOne()
    {
        var odometer = new Odometer(2018);
        Assert.That(odometer.Share, Is.EqualTo(1f));

        odometer.Show(150);
        Assert.That((odometer.Before, odometer.Now, odometer.Share), Is.EqualTo((2018, 150, 0f)));

        odometer.Tick(Odometer.RollFor);
        Assert.That(odometer.Share, Is.EqualTo(1f));
    }

    [Test]
    public void ShowingTheSameNumberDoesNotRollAgain()
    {
        var odometer = new Odometer(0);
        odometer.Show(150);
        odometer.Tick(1f);
        odometer.Show(150);

        Assert.That(odometer.Share, Is.EqualTo(1f));
        Assert.That(odometer.Before, Is.EqualTo(0));
    }

    [Test]
    public void DigitsLineUpFromTheRight()
    {
        var odometer = new Odometer(950);
        odometer.Show(1100);

        // Place 0 is the ones. A space means the number has no digit there.
        Assert.That(odometer.Digits.Select(d => $"{d.Before}{d.Now}"), Is.EqualTo(new[] { "00", "50", "91", " 1" }));
    }
}
