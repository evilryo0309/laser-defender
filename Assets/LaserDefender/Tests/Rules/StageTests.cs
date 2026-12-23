using System.Linq;
using Kit;
using LaserDefender;
using NUnit.Framework;

public class StageTests
{
    private const float Frame = 1f / 60f;

    private static Stage Open(bool calm = false) =>
        new Stage(new Session(new[] { Fight.Target(), Fight.Target() }, Fight.Wide, seed: 1, best: 0, calm: calm), Words.En, calm);

    private static void Play(Stage stage, float seconds, Controls controls = default)
    {
        for (var left = seconds; left > 0f; left -= Frame) stage.Advance(Frame, controls, press: false);
    }

    [Test]
    public void TheDigitsShowTheYearOnTheTitleAndRollToTheScore()
    {
        var stage = Open();
        Assert.That(stage.Digits.Now, Is.EqualTo(2018));

        stage.Advance(Frame, default, press: true);

        Assert.That((stage.Digits.Before, stage.Digits.Now), Is.EqualTo((2018, 0)));
        Assert.That(stage.Digits.Share, Is.LessThan(1f));
    }

    [TestCase(true, "Hold to fire, drag to move")]
    [TestCase(false, "← → to move, hold space to fire")]
    public void ThePlayerReadsHowToPlayWithWhatIsAtHand(bool touch, string howTo)
    {
        var stage = Open();
        stage.Touch = touch;

        Assert.That(stage.HowTo, Is.EqualTo(howTo));
    }

    [Test]
    public void TheProgressClimbsAsTheWavesFall()
    {
        var stage = Open();
        stage.Advance(Frame, default, press: true);
        Assert.That(stage.Progress, Is.EqualTo(0f));

        Play(stage, 2f, new Controls(fire: true));

        Assert.That(stage.Session.Flow.Step, Is.EqualTo(FlowStep.Cleared));
        Assert.That(stage.Progress, Is.EqualTo(1f).Within(0.01f));
    }

    [Test]
    public void AKillIsKeptWhileItsEffectPlaysAndThenForgotten()
    {
        var stage = Open();
        stage.Advance(Frame, default, press: true);
        while (stage.Session.Flow.Step == FlowStep.Playing) stage.Advance(Frame, new Controls(fire: true), press: false);

        var kill = stage.Effects.Single(e => e.What.What == What.EnemyDown);
        Assert.That(kill.Age, Is.EqualTo(0f));
        Assert.That(stage.Shake, Is.EqualTo(1f));

        Play(stage, 0.14f);
        Assert.That(stage.Shake, Is.InRange(0.1f, 0.4f));

        Play(stage, 2f);
        Assert.That(stage.Effects.Any(e => e.What.What == What.EnemyDown), Is.False);
        Assert.That(stage.Shake, Is.EqualTo(0f));
    }

    [Test]
    public void ReducedMotionNeverShakes()
    {
        var stage = Open(calm: true);
        stage.Advance(Frame, default, press: true);
        while (stage.Session.Flow.Step == FlowStep.Playing) stage.Advance(Frame, new Controls(fire: true), press: false);

        Assert.That(stage.Shake, Is.EqualTo(0f));
    }
}
