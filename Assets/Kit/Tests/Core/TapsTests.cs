using System.Collections.Generic;
using Kit;
using NUnit.Framework;

public class TapsTests
{
    private enum Pick { Left, Right }

    private static readonly IReadOnlyList<Button<Pick>> Two = new[]
    {
        new Button<Pick>(Pick.Left, "left", new Zone(50f, 50f, 80f, 40f)),
        new Button<Pick>(Pick.Right, "right", new Zone(150f, 50f, 80f, 40f)),
    };

    private readonly Taps<Pick> taps = new Taps<Pick>();

    [Test]
    public void AFingerThatLiftsWhereItLandedChoosesThatButton()
    {
        Assert.That(taps.Follow(true, true, 50f, 50f, Two), Is.Null);
        Assert.That(taps.Down, Is.EqualTo(Pick.Left));
        Assert.That(taps.Follow(false, true, 60f, 50f, Two), Is.Null);

        Assert.That(taps.Follow(false, false, 0f, 0f, Two), Is.EqualTo(Pick.Left));
        Assert.That(taps.Down, Is.Null);
        Assert.That(taps.Follow(false, false, 50f, 50f, Two), Is.Null);
    }

    [Test]
    public void AClickInsideOneFrameCounts() =>
        Assert.That(taps.Follow(true, false, 150f, 50f, Two), Is.EqualTo(Pick.Right));

    [Test]
    public void AFingerThatSlidesOffChoosesNothing()
    {
        taps.Follow(true, true, 50f, 50f, Two);
        taps.Follow(false, true, 150f, 50f, Two);

        Assert.That(taps.Down, Is.Null);
        Assert.That(taps.Follow(false, false, 150f, 50f, Two), Is.Null);
    }

    [Test]
    public void AFingerThatSlidesOnFromOutsideChoosesNothing()
    {
        taps.Follow(true, true, 100f, 200f, Two);
        taps.Follow(false, true, 50f, 50f, Two);

        Assert.That(taps.Follow(false, false, 50f, 50f, Two), Is.Null);
    }

    [Test]
    public void AFingerFromTheScreenBeforeDoesNotPressTheNextOne()
    {
        taps.Follow(true, true, 50f, 50f, Two);
        var next = new[] { new Button<Pick>(Pick.Right, "right", new Zone(50f, 50f, 80f, 40f)) };
        taps.Follow(false, true, 50f, 50f, next);

        Assert.That(taps.Follow(false, false, 50f, 50f, next), Is.Null);
    }
}
