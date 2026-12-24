using Kit;
using NUnit.Framework;

public class PauseProbeTests
{
    // The field is drawn at half size, on a screen with two pixels for each pixel of the page.
    private static readonly View Half = View.Fit(800f, 400f, 1600f, 800f, 2f);

    [Test]
    public void AScriptFindsTheCornerButtonsInPixelsOfThePage() => Assert.That(
        PauseProbe.Describe(new Pause(), PauseWords.En, Half, canPause: true),
        Is.EqualTo("\"pause\":\"Off\",\"buttons\":{\"Sound\":[370,30,56,56],\"Pause\":[314,30,56,56]}"));

    [Test]
    public void AScreenWithoutAPauseHasNoPauseButton() => Assert.That(
        PauseProbe.Describe(new Pause(), PauseWords.En, Half, canPause: false),
        Is.EqualTo("\"pause\":\"Off\",\"buttons\":{\"Sound\":[370,30,56,56]}"));

    [Test]
    public void ThePauseScreenGivesItsChoicesInstead()
    {
        var pause = new Pause();
        pause.Open();

        var text = PauseProbe.Describe(pause, PauseWords.En, Half, canPause: true);

        Assert.That(text, Does.StartWith("\"pause\":\"Menu\",\"buttons\":{\"Sound\":[370,30,56,56],\"GoOn\":[200,"));
        Assert.That(text, Does.Contain("\"StartAgain\":[200,"));
        Assert.That(text, Does.Contain("\"Title\":[200,"));
        Assert.That(text, Does.Not.Contain("\"Pause\""));
    }
}
