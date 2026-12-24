using Kit;
using NUnit.Framework;

public class CornerTests
{
    /// <summary>A desktop, a phone, a phone held sideways, and a phone that shows a level of the other shape.</summary>
    private static readonly View[] Views =
    {
        View.Fit(1440f, 900f, 864f, 540f),
        View.Fit(720f, 1392f, 393f, 760f, 2f),
        View.Fit(1688f, 692f, 844f, 346f, 2f),
        View.Fit(1688f, 692f, 390f, 800f, 2f),
    };

    [Test]
    public void AFingerHasFortyFourPixelsForEachButton([ValueSource(nameof(Views))] View view, [Values] CornerButton button, [Values(-21.5f, 0f, 21.5f)] float aside)
    {
        float x = Corner.X(view, button), y = Corner.Y(view), pixels = aside * view.Pixel;

        Assert.That(Corner.At(view, x + pixels, y, canPause: true), Is.EqualTo(button));
        Assert.That(Corner.At(view, x, y + pixels, canPause: true), Is.EqualTo(button));
    }

    [Test]
    public void TheButtonsAreOnTheScreen([ValueSource(nameof(Views))] View view, [Values] CornerButton button)
    {
        Assert.That(Corner.X(view, button), Is.InRange(view.Left + 22f * view.Pixel, view.Right - 22f * view.Pixel));
        Assert.That(Corner.Y(view), Is.InRange(view.Top + 22f * view.Pixel, view.Bottom));
    }

    [Test]
    public void AScreenWithoutAPauseHasOnlyTheSoundButton()
    {
        var view = Views[0];

        Assert.That(Corner.At(view, Corner.X(view, CornerButton.Pause), Corner.Y(view), canPause: false), Is.Null);
        Assert.That(Corner.At(view, Corner.X(view, CornerButton.Sound), Corner.Y(view), canPause: false), Is.EqualTo(CornerButton.Sound));
    }

    [Test]
    public void APressElsewhereIsForTheGame([ValueSource(nameof(Views))] View view) =>
        Assert.That(Corner.At(view, (view.Left + view.Right) / 2f, view.Bottom - 90f, canPause: true), Is.Null);
}
