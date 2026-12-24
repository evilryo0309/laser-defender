using System.Linq;
using Kit;
using NUnit.Framework;

public class PauseScreenTests
{
    private static readonly View[] Views =
    {
        View.Fit(1440f, 900f, 864f, 540f),
        View.Fit(720f, 1392f, 393f, 760f, 2f),
        // A phone held sideways, with the bars of the page and of the browser.
        View.Fit(1688f, 592f, 913f, 320f, 2f),
        // The same phone while it still shows a level that was started upright, and the other way round.
        View.Fit(1688f, 592f, 390f, 800f, 2f),
        View.Fit(720f, 1392f, 844f, 346f, 2f),
    };

    private static PauseScreen Lay(View view, bool turned)
    {
        var pause = new Pause();
        pause.Open();
        if (turned) pause.Turn(away: true);
        return PauseScreen.Lay(pause, PauseWords.En, view);
    }

    [Test]
    public void EachChoiceHasAButtonWithItsWords()
    {
        var screen = Lay(Views[0], turned: false);

        Assert.That(screen.Title, Is.EqualTo("PAUSED"));
        Assert.That(screen.Line, Is.Null);
        Assert.That(screen.Buttons.Select(button => (button.Choice, button.Label)), Is.EqualTo(new[]
        {
            (PauseChoice.GoOn, "Go on"), (PauseChoice.StartAgain, "Start again"), (PauseChoice.Title, "Back to title"),
        }));
    }

    [Test]
    public void ATurnedPhoneIsAskedToTurnBack()
    {
        var screen = Lay(Views[3], turned: true);

        Assert.That((screen.Title, screen.Line), Is.EqualTo(("SCREEN TURNED", "Turn it back to go on with this level")));
        Assert.That(screen.Buttons.Select(button => (button.Choice, button.Label)), Is.EqualTo(new[] { (PauseChoice.StartAgain, "Start again this way") }));
    }

    [Test]
    public void OnlyThePickedButtonStandsOut()
    {
        var pause = new Pause();
        pause.Open();
        pause.Move(1);

        var screen = PauseScreen.Lay(pause, PauseWords.En, Views[0]);

        Assert.That(screen.Buttons.Select(button => button.Main), Is.EqualTo(new[] { false, true, false }));
    }

    [Test]
    public void EveryButtonIsEasyToHitAndOnTheScreen([ValueSource(nameof(Views))] View view, [Values] bool turned)
    {
        var buttons = Lay(view, turned).Buttons;
        Assert.That(buttons, Is.Not.Empty);
        foreach (var zone in buttons.Select(button => button.Zone))
        {
            Assert.That(zone.Height / view.Pixel, Is.GreaterThanOrEqualTo(44f));
            Assert.That(zone.Left, Is.GreaterThanOrEqualTo(view.Left + 16f * view.Pixel));
            Assert.That(zone.Right, Is.LessThanOrEqualTo(view.Right - 16f * view.Pixel));
            Assert.That(zone.Bottom, Is.LessThanOrEqualTo(view.Bottom - 8f * view.Pixel));
        }
        for (var i = 1; i < buttons.Count; i++)
            Assert.That((buttons[i].Zone.Top - buttons[i - 1].Zone.Bottom) / view.Pixel, Is.GreaterThanOrEqualTo(8f));
    }

    [Test]
    public void TheWordsStandOverTheButtonsAndUnderTheTopEdge([ValueSource(nameof(Views))] View view, [Values] bool turned)
    {
        var screen = Lay(view, turned);
        var last = turned ? screen.LineY : screen.TitleY;

        Assert.That(screen.Buttons[0].Zone.Top - last, Is.GreaterThanOrEqualTo(12f * view.Pixel));
        Assert.That(screen.TitleY - view.Top, Is.GreaterThanOrEqualTo(34f * view.Pixel));
    }
}
