using Kit;
using NUnit.Framework;

public class PauseTests
{
    private static Pause Opened()
    {
        var pause = new Pause();
        pause.Open();
        return pause;
    }

    private static Pause Turned()
    {
        var pause = new Pause();
        pause.Turn(away: true);
        return pause;
    }

    [Test]
    public void TheGameRunsUntilSomethingPausesIt()
    {
        var pause = new Pause();

        Assert.That(pause.IsOn, Is.False);
        Assert.That(pause.Choices, Is.Empty);
        Assert.That(pause.Take(PauseChoice.GoOn), Is.False);
    }

    [Test]
    public void ThePauseScreenOffersThreeWaysOut()
    {
        Assert.That(Opened().Step, Is.EqualTo(PauseStep.Menu));
        Assert.That(Opened().Choices, Is.EqualTo(new[] { PauseChoice.GoOn, PauseChoice.StartAgain, PauseChoice.Title }));
    }

    [Test]
    public void EveryWayOutEndsThePause([Values] PauseChoice choice)
    {
        var pause = Opened();

        Assert.That(pause.Take(choice), Is.True);
        Assert.That(pause.IsOn, Is.False);
    }

    [Test]
    public void ATurnedPhoneCannotGoOnButCanStartAgain()
    {
        var pause = Turned();

        Assert.That(pause.Step, Is.EqualTo(PauseStep.Turned));
        Assert.That(pause.Choices, Is.EqualTo(new[] { PauseChoice.StartAgain }));
        Assert.That(pause.Take(PauseChoice.GoOn), Is.False);
        Assert.That(pause.IsOn, Is.True);
        Assert.That(pause.Take(PauseChoice.StartAgain), Is.True);
        Assert.That(pause.IsOn, Is.False);
    }

    [Test]
    public void APhoneThatIsTurnedBackWaitsOnThePauseScreen()
    {
        var pause = Turned();

        pause.Turn(away: false);

        Assert.That(pause.Step, Is.EqualTo(PauseStep.Menu));
    }

    [Test]
    public void AScreenThatStillFitsDoesNotOpenThePause()
    {
        var pause = new Pause();

        pause.Turn(away: false);

        Assert.That(pause.IsOn, Is.False);
    }

    [Test]
    public void ThePauseButtonDoesNotHideThatThePhoneIsTurned()
    {
        var pause = Turned();

        pause.Open();

        Assert.That(pause.Step, Is.EqualTo(PauseStep.Turned));
    }

    [Test]
    public void TheArrowKeysGoRoundTheChoices()
    {
        var pause = Opened();
        Assert.That(pause.Picked, Is.EqualTo(PauseChoice.GoOn));

        pause.Move(1);
        Assert.That(pause.Picked, Is.EqualTo(PauseChoice.StartAgain));

        pause.Move(-1);
        pause.Move(-1);
        Assert.That(pause.Picked, Is.EqualTo(PauseChoice.Title));

        pause.Move(1);
        Assert.That(pause.Picked, Is.EqualTo(PauseChoice.GoOn));
    }

    [Test]
    public void EveryPauseStartsOnTheFirstChoice()
    {
        var pause = Opened();
        pause.Move(1);
        pause.Turn(away: true);
        Assert.That(pause.Picked, Is.EqualTo(PauseChoice.StartAgain));

        pause.Turn(away: false);
        Assert.That(pause.Picked, Is.EqualTo(PauseChoice.GoOn));
        pause.Move(1);
        pause.Take(PauseChoice.GoOn);
        pause.Open();

        Assert.That(pause.Picked, Is.EqualTo(PauseChoice.GoOn));
    }

    [Test]
    public void AKeyWithNothingToChooseIsHarmless()
    {
        var pause = new Pause();

        Assert.That(() => pause.Move(1), Throws.Nothing);
        Assert.That(pause.IsOn, Is.False);
    }
}
