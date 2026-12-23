using System;
using System.Collections.Generic;
using System.Linq;
using Kit;
using LaserDefender;
using NUnit.Framework;

public class SessionTests
{
    private const float Frame = 1f / 60f;
    private static readonly Controls Fire = new Controls(fire: true);

    private static readonly Level Easy = Fight.Target();
    private static readonly Level Deadly = Fight.Target(shotsPerSecond: 60f);

    private static Session Start(params Level[] levels) => Start(false, levels);

    private static Session Start(bool calm, params Level[] levels)
    {
        var session = new Session(levels, Fight.Wide, seed: 1, best: 0, calm: calm);
        session.Advance(Frame, default, press: true);
        return session;
    }

    private static List<Happening> Play(Session session, float seconds, Controls controls = default)
    {
        var log = new List<Happening>();
        for (var left = seconds; left > 0f; left -= Frame)
        {
            session.Advance(Frame, controls, press: false);
            log.AddRange(session.Happenings);
        }
        return log;
    }

    [Test]
    public void ThePressThatStartsTheGameBringsTheFirstWave()
    {
        var session = new Session(new[] { Easy }, Fight.Wide, seed: 1, best: 0, calm: false);
        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Title));

        session.Advance(Frame, default, press: true);

        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Playing));
        Assert.That(session.Happenings.Select(h => h.What), Does.Contain(What.LevelStarted));
        Assert.That(session.Battle.Total, Is.EqualTo(1));
    }

    [Test]
    public void DowningAnEnemyScoresAndClearingPaysForEachHitLeft()
    {
        var session = Start(Easy, Easy);
        Play(session, 2f, Fire);

        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Cleared));
        // 150 for the enemy, and 3 x 300 for an unhurt ship.
        Assert.That(session.Score.Now, Is.EqualTo(1050));
    }

    [Test]
    public void TheNextLevelStartsWithAWholeShipAndTheScoreSoFar()
    {
        var session = Start(Easy, Easy);
        Play(session, 2f, Fire);
        Play(session, LevelFlow.ClearedFor);

        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Playing));
        Assert.That(session.Flow.Level, Is.EqualTo(1));
        Assert.That(session.Battle.Ship.HitsLeft, Is.EqualTo(Ship.Hits));
        Assert.That(session.Score.Now, Is.EqualTo(1050));
    }

    [Test]
    public void PlayingALostLevelAgainGoesBackToTheScoreItStartedWith()
    {
        var session = Start(Easy, Deadly);
        Play(session, 2f, Fire);
        Play(session, LevelFlow.ClearedFor);
        Play(session, 20f);
        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Lost));

        session.Advance(Frame, default, press: true);

        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Playing));
        Assert.That(session.Flow.Level, Is.EqualTo(1));
        Assert.That(session.Score.Now, Is.EqualTo(1050));
    }

    [Test]
    public void ANewGameAfterAWinStartsFromZero()
    {
        var session = Start(Easy);
        Play(session, 3f, Fire);
        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Won));

        session.Advance(Frame, default, press: true);
        session.Advance(Frame, default, press: true);

        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Playing));
        Assert.That(session.Score.Now, Is.EqualTo(0));
        Assert.That(session.Score.Best, Is.EqualTo(1050));
    }

    [Test]
    public void AKillHoldsTheWorldStillForAMoment()
    {
        // The battle clock falls behind by 0.03 s for the first hit and 0.08 s for the second.
        var session = Start(Easy);
        while (session.Flow.Step == FlowStep.Playing) session.Advance(Frame, Fire, press: false);
        var held = Behind(session);

        Assert.That(held, Is.EqualTo(0.11f).Within(0.01f));
    }

    [Test]
    public void ReducedMotionNeverHoldsTheWorld()
    {
        var session = Start(calm: true, Easy);
        while (session.Flow.Step == FlowStep.Playing) session.Advance(Frame, Fire, press: false);

        Assert.That(Behind(session), Is.EqualTo(0f).Within(0.01f));
    }

    // Runs well past the last hold, then compares the two clocks.
    private static float Behind(Session session)
    {
        Play(session, 0.5f);
        return session.Time - session.Battle.Time;
    }

    [Test]
    public void ALostShipLosesTheLevel()
    {
        var session = Start(Deadly);
        var log = Play(session, 10f);

        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Lost));
        Assert.That(log.Count(h => h.What == What.LevelLost), Is.EqualTo(1));
    }

    [Test]
    public void ALongFrameDoesNotSkipTheFight()
    {
        var session = Start(Deadly);

        session.Advance(30f, default, press: false);

        Assert.That(session.Battle.Time, Is.LessThan(0.2f));
        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Playing));
    }

    [Test]
    public void ATurnedPhoneGetsItsNewFieldAtTheNextLevel()
    {
        var session = Start(Easy, Easy);
        session.Resize(Fight.Tall);
        Play(session, 0.1f);
        Assert.That(session.Battle.Field, Is.SameAs(Fight.Wide));

        Play(session, 2f, Fire);
        Play(session, LevelFlow.ClearedFor);

        Assert.That(session.Battle.Field, Is.SameAs(Fight.Tall));
    }

    [Test]
    public void TheTitleTakesANewFieldAtOnce()
    {
        var session = new Session(new[] { Easy }, Fight.Wide, seed: 1, best: 0, calm: false);

        session.Resize(Fight.Tall);

        Assert.That(session.Battle.Field, Is.SameAs(Fight.Tall));
    }
}
