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
    public void TurningThePhoneDuringALevelHoldsTheBattle()
    {
        var session = Start(Easy, Easy);
        Play(session, 0.5f);
        var time = session.Battle.Time;

        session.Resize(Fight.Tall);
        Play(session, 1f, Fire);

        Assert.That(session.Battle.Time, Is.EqualTo(time));
        Assert.That(session.Pause.Step, Is.EqualTo(PauseStep.Turned));
        Assert.That(session.Battle.Field, Is.SameAs(Fight.Wide));
    }

    [Test]
    public void TurningThePhoneBackLetsThePlayerGoOnWithTheSameBattle()
    {
        var session = Start(Easy, Easy);
        Play(session, 0.5f);
        var battle = session.Battle;
        session.Resize(Fight.Tall);

        session.Resize(Fight.Wide);
        Assert.That(session.Pause.Step, Is.EqualTo(PauseStep.Menu));
        session.Advance(Frame, default, press: false, PauseChoice.GoOn);
        var time = battle.Time;
        Play(session, 0.5f);

        Assert.That(session.Battle, Is.SameAs(battle));
        Assert.That(battle.Time, Is.GreaterThan(time + 0.4f));
    }

    [Test]
    public void ATurnedPhoneCanStartTheLevelAgainInItsNewShape()
    {
        var session = Start(Easy, Easy);
        Play(session, 2f, Fire);
        Play(session, LevelFlow.ClearedFor);
        session.Resize(Fight.Tall);

        session.Advance(Frame, default, press: false, PauseChoice.StartAgain);

        Assert.That(session.Pause.IsOn, Is.False);
        Assert.That(session.Battle.Field, Is.SameAs(Fight.Tall));
        Assert.That((session.Flow.Step, session.Flow.Level), Is.EqualTo((FlowStep.Playing, 1)));
        Assert.That(session.Score.Now, Is.EqualTo(1050));
    }

    [Test]
    public void ABrowserBarThatComesOrGoesDoesNotStopTheLevel()
    {
        var session = new Session(new[] { Easy }, Fight.Low, seed: 1, best: 0, calm: false);
        session.Advance(Frame, default, press: true);

        session.Resize(Fight.Lowest);

        Assert.That(session.Pause.IsOn, Is.False);
    }

    [Test]
    public void APhoneTurnedAfterALevelGetsTheNextOneInItsNewShape()
    {
        var session = Start(Easy, Easy);
        Play(session, 2f, Fire);
        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Cleared));

        session.Resize(Fight.Tall);
        Play(session, LevelFlow.ClearedFor);

        Assert.That(session.Pause.IsOn, Is.False);
        Assert.That(session.Battle.Field, Is.SameAs(Fight.Tall));
    }

    [Test]
    public void ALostGameFillsATurnedPhone()
    {
        var session = Start(Easy, Deadly);
        Play(session, 2f, Fire);
        Play(session, LevelFlow.ClearedFor);
        Play(session, 20f);
        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Lost));

        session.Resize(Fight.Tall);

        Assert.That(session.Battle.Field, Is.SameAs(Fight.Tall));
        Assert.That((session.Flow.Step, session.Pause.IsOn, session.Battle.Ship.Alive), Is.EqualTo((FlowStep.Lost, false, false)));
        session.Advance(Frame, default, press: true);
        Assert.That((session.Flow.Step, session.Flow.Level, session.Score.Now), Is.EqualTo((FlowStep.Playing, 1, 1050)));
    }

    [Test]
    public void AClearedLevelFillsATurnedPhoneAndKeepsWhatWasWon([Values(1, 2)] int levels)
    {
        var session = Start(Enumerable.Repeat(Easy, levels).ToArray());
        while (session.Flow.Step == FlowStep.Playing) session.Advance(Frame, new Controls(steer: 0.05f, fire: true), press: false);
        var (step, age, place) = (session.Flow.Step, session.Flow.Age, session.Battle.Ship.X / Fight.Wide.Width);

        session.Resize(Fight.Tall);
        var ship = session.Battle.Ship;

        Assert.That(session.Battle.Field, Is.SameAs(Fight.Tall));
        Assert.That((session.Flow.Step, session.Flow.Age, session.Score.Now, ship.HitsLeft), Is.EqualTo((step, age, 1050, Ship.Hits)));
        Assert.That(ship.X / Fight.Tall.Width, Is.EqualTo(place).Within(0.001f));
        Assert.That(session.Battle.Down, Is.EqualTo(session.Battle.Total));
        Assert.That(session.Battle.Enemies.Any(enemy => enemy.Alive), Is.False);
    }

    // The first wave of level 2 has eight places on a desktop and six on a phone.
    [TestCase(0, 6)]
    [TestCase(1, 6)]
    public void TheWaveThatWonMarchesOnInTheNewShape(int level, int room)
    {
        var session = Start(Levels.All[level]);
        while (session.Flow.Step == FlowStep.Playing) session.Advance(Frame, default, press: false);
        var left = session.Battle.Enemies.Where(enemy => enemy.Alive).Sum(enemy => enemy.HitsLeft);
        Assert.That(left, Is.EqualTo(session.Battle.Enemies.Count * Battle.GuardHits));

        session.Resize(Fight.Tall);
        Play(session, 1f);

        var wave = session.Battle.Enemies.Where(enemy => enemy.Alive).ToArray();
        Assert.That(wave.Length, Is.EqualTo(room));
        Assert.That(wave.Select(enemy => enemy.X), Is.All.InRange(Fight.Tall.EnemyRadius, Fight.Tall.Width - Fight.Tall.EnemyRadius));
        Assert.That(wave.Select(enemy => enemy.Radius), Is.All.EqualTo(Fight.Tall.EnemyRadius));
    }

    [Test]
    public void OnlyTheEnemiesThatWereLeftAreThereAfterATurn()
    {
        var session = Start(new Level(new[] { new Wave(new[] { new Row(4), new Row(4) }, new[] { new Row(3), new Row(3) }) }, marchSpeed: 70f, shotsPerSecond: 0.5f));
        while (session.Battle.Down < 2 && session.Flow.Step == FlowStep.Playing) session.Advance(Frame, Fire, press: false);
        while (session.Flow.Step == FlowStep.Playing) session.Advance(Frame, default, press: false);
        var hits = session.Battle.Enemies.Where(enemy => enemy.Alive).Select(enemy => enemy.HitsLeft).OrderBy(left => left).ToArray();
        Assert.That(hits.Length, Is.EqualTo(6));

        session.Resize(Fight.Tall);

        Assert.That(session.Battle.Enemies.Count, Is.EqualTo(6));
        Assert.That(session.Battle.Enemies.Where(enemy => enemy.Alive).Select(enemy => enemy.HitsLeft).OrderBy(left => left), Is.EqualTo(hits));
    }

    [Test]
    public void APauseHoldsEverythingUntilThePlayerGoesOn()
    {
        var session = Start(Easy, Easy);
        Play(session, 0.5f, Fire);
        var (time, age, shots) = (session.Battle.Time, session.Flow.Age, session.Battle.Shots.Count);

        session.Halt();
        var log = Play(session, 5f, Fire);

        Assert.That((session.Battle.Time, session.Flow.Age, session.Battle.Shots.Count), Is.EqualTo((time, age, shots)));
        // Sounds answer what happened, so a pause has to be silent.
        Assert.That(log, Is.Empty);

        session.Advance(Frame, default, press: false, PauseChoice.GoOn);
        Play(session, 0.2f);
        Assert.That(session.Battle.Time, Is.GreaterThan(time));
    }

    [Test]
    public void APressDoesNotReachThePausedGame()
    {
        var session = Start(Easy);
        session.Halt();

        session.Advance(Frame, Fire, press: true);

        Assert.That(session.Pause.Step, Is.EqualTo(PauseStep.Menu));
    }

    [Test]
    public void StartingAgainGoesBackToTheStartOfTheSameLevel()
    {
        var session = Start(Easy, Fight.Target());
        Play(session, 2f, Fire);
        Play(session, LevelFlow.ClearedFor);
        Play(session, 0.5f, Fire);
        var battle = session.Battle;

        session.Halt();
        session.Advance(Frame, default, press: false, PauseChoice.StartAgain);

        Assert.That(session.Battle, Is.Not.SameAs(battle));
        Assert.That((session.Flow.Step, session.Flow.Level), Is.EqualTo((FlowStep.Playing, 1)));
        Assert.That(session.Score.Now, Is.EqualTo(1050));
        Assert.That(session.Happenings.Select(h => h.What), Does.Contain(What.LevelStarted));
    }

    [Test]
    public void ALevelStartedAgainAfterItWasClearedPaysOnlyOnce()
    {
        var session = Start(Easy, Easy);
        Play(session, 2f, Fire);
        Assert.That(session.Score.Now, Is.EqualTo(1050));

        session.Halt();
        session.Advance(Frame, default, press: false, PauseChoice.StartAgain);

        Assert.That((session.Flow.Step, session.Flow.Level, session.Score.Now), Is.EqualTo((FlowStep.Playing, 0, 0)));
    }

    [Test]
    public void ThePauseScreenLeadsBackToTheTitle()
    {
        var session = Start(Easy);
        session.Halt();

        session.Advance(Frame, default, press: false, PauseChoice.Title);

        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Title));
        Assert.That(session.Pause.IsOn, Is.False);
        session.Advance(Frame, default, press: true);
        Assert.That((session.Flow.Step, session.Score.Now), Is.EqualTo((FlowStep.Playing, 0)));
    }

    [Test]
    public void ThereIsNothingToPauseOnTheTitleAndTheEndScreens()
    {
        var title = new Session(new[] { Easy }, Fight.Wide, seed: 1, best: 0, calm: false);
        title.Halt();
        Assert.That((title.CanPause, title.Pause.IsOn), Is.EqualTo((false, false)));

        var lost = Start(Deadly);
        Assert.That(lost.CanPause, Is.True);
        Play(lost, 10f);
        Assert.That(lost.Flow.Step, Is.EqualTo(FlowStep.Lost));
        lost.Halt();
        Assert.That((lost.CanPause, lost.Pause.IsOn), Is.EqualTo((false, false)));
    }

    [Test]
    public void TheTitleTakesANewFieldAtOnce()
    {
        var session = new Session(new[] { Easy }, Fight.Wide, seed: 1, best: 0, calm: false);

        session.Resize(Fight.Tall);

        Assert.That(session.Battle.Field, Is.SameAs(Fight.Tall));
    }
}
