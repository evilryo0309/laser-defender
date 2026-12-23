using System;
using System.Linq;
using LaserDefender;
using NUnit.Framework;

public class BattleTests
{
    private static Controls Steer(float steer) => new Controls(steer: steer);

    [Test]
    public void HoldingFireShootsFiveTimesASecond()
    {
        var level = new Level(new[] { Wave.Boss(escorts: 0) }, marchSpeed: 0f, shotsPerSecond: 0f, watches: false);
        var fight = new Fight(level).Fire(0.99f);

        Assert.That(fight.Count(What.ShotFired), Is.EqualTo(5));
    }

    [Test]
    public void TheShipStopsAtBothEdges()
    {
        var fight = new Fight(Fight.Target()).Run(5f, _ => Steer(-1f));
        Assert.That(fight.Battle.Ship.X, Is.EqualTo(Fight.Wide.ShipMin));

        fight.Run(5f, _ => Steer(1f));
        Assert.That(fight.Battle.Ship.X, Is.EqualTo(Fight.Wide.ShipMax));
    }

    [Test]
    public void AFingerPullsTheShipToItselfAndNoFurther()
    {
        var fight = new Fight(Fight.Target()).Run(1f, _ => new Controls(target: 700f));

        Assert.That(fight.Battle.Ship.X, Is.EqualTo(700f).Within(0.01f));
    }

    [Test]
    public void AFingerCannotMoveTheShipFasterThanTheKeysDo()
    {
        var finger = new Fight(Fight.Target()).Run(0.25f, _ => new Controls(target: 5000f));
        var keys = new Fight(Fight.Target()).Run(0.25f, _ => Steer(1f));

        Assert.That(finger.Battle.Ship.X, Is.EqualTo(keys.Battle.Ship.X));
    }

    [Test]
    public void TheSecondHitDownsAnEnemyForOneHundredFiftyPoints()
    {
        var fight = new Fight(Fight.Target()).Fire(5f);

        Assert.That(fight.Count(What.EnemyHit), Is.EqualTo(1));
        Assert.That(fight.Log.Single(h => h.What == What.EnemyDown).Points, Is.EqualTo(150));
    }

    [Test]
    public void TheLevelIsClearedWhenItsLastWaveIsDown()
    {
        var level = new Level(new[] { new Wave(new[] { new Row(1) }), new Wave(new[] { new Row(1) }) }, marchSpeed: 0f, shotsPerSecond: 0f, watches: false);
        var fight = new Fight(level).Fire(20f);

        Assert.That(fight.Battle.Outcome, Is.EqualTo(Outcome.Cleared));
        Assert.That(fight.Count(What.EnemyDown), Is.EqualTo(2));
        Assert.That(fight.Battle.Down, Is.EqualTo(2));
        Assert.That(fight.Battle.Total, Is.EqualTo(2));
    }

    [Test]
    public void EnemiesArriveOneAfterAnother()
    {
        var level = new Level(new[] { new Wave(new[] { new Row(3) }) }, marchSpeed: 0f, shotsPerSecond: 0f, watches: false);
        var fight = new Fight(level).Wait(Battle.ArriveEvery * 1.5f);
        Assert.That(fight.Battle.Enemies.Count(e => e.Born > 0f), Is.EqualTo(2));

        fight.Wait(3f);
        Assert.That(fight.Battle.Enemies.Count(e => e.Born >= 1f), Is.EqualTo(3));
    }

    [Test]
    public void TheFormationTurnsAtTheEdgesAndNeverLeavesTheField()
    {
        var level = new Level(new[] { new Wave(new[] { new Row(3, -0.25f), new Row(3, 0.25f) }) }, marchSpeed: 200f, shotsPerSecond: 0f, watches: false);
        foreach (var field in new[] { Fight.Wide, Fight.Tall, Fight.Short })
        {
            float left = float.MaxValue, right = float.MinValue;
            new Fight(level, field).Run(20f, battle =>
            {
                left = Math.Min(left, battle.Enemies.Min(e => e.X - e.Radius));
                right = Math.Max(right, battle.Enemies.Max(e => e.X + e.Radius));
                return default;
            });

            Assert.That(left, Is.InRange(0f, 20f));
            Assert.That(right, Is.InRange(field.Width - 20f, field.Width));
        }
    }

    [Test]
    public void CrossingRowsMoveInOppositeDirections()
    {
        var level = new Level(new[] { new Wave(new[] { new Row(3), new Row(3) }, march: March.Crossing) }, marchSpeed: 80f, shotsPerSecond: 0f, watches: false);
        var fight = new Fight(level).Wait(3f);
        var top = fight.Battle.Enemies[0].X;
        var bottom = fight.Battle.Enemies[3].X;

        fight.Wait(0.1f);

        Assert.That(Math.Sign(fight.Battle.Enemies[0].X - top), Is.EqualTo(-Math.Sign(fight.Battle.Enemies[3].X - bottom)));
        Assert.That(fight.Battle.Enemies[0].X, Is.Not.EqualTo(top));
    }

    [Test]
    public void EnemiesShootAtTheRateOfTheLevel()
    {
        var level = new Level(new[] { new Wave(new[] { new Row(4) }) }, marchSpeed: 0f, shotsPerSecond: 0.5f, watches: false, boltSpeed: 1f);
        var fight = new Fight(level).Wait(60f);

        // 4 enemies x 0.5 shots a second x 60 s = 120.
        Assert.That(fight.Count(What.BoltFired), Is.InRange(90, 150));
    }

    [Test]
    public void ThreeHitsLoseTheShip()
    {
        var fight = new Fight(Fight.Target(shotsPerSecond: 3f)).Wait(60f);

        Assert.That(fight.Battle.Outcome, Is.EqualTo(Outcome.Lost));
        Assert.That(fight.Count(What.ShipHit), Is.EqualTo(2));
        Assert.That(fight.Count(What.ShipDown), Is.EqualTo(1));
        Assert.That(fight.Battle.Ship.HitsLeft, Is.EqualTo(0));
    }

    [Test]
    public void AHitShipIsSafeForAMoment()
    {
        var fight = new Fight(Fight.Target(shotsPerSecond: 60f));
        var clock = 0f;
        var hits = new System.Collections.Generic.List<float>();
        fight.Run(60f, _ =>
        {
            clock += Fight.Tick;
            if (fight.Count(What.ShipHit) + fight.Count(What.ShipDown) > hits.Count) hits.Add(clock);
            return default;
        });

        Assert.That(hits.Count, Is.GreaterThanOrEqualTo(2));
        Assert.That(hits[1] - hits[0], Is.GreaterThanOrEqualTo(Ship.SafeAfterHit - 0.05f));
    }

    [Test]
    public void ADiverComesDownAtTheShipAndGoesBackToItsPlace()
    {
        var level = new Level(new[] { new Wave(new[] { new Row(1) }) }, marchSpeed: 0f, shotsPerSecond: 0f, watches: false, diveEvery: 2f);
        var fight = new Fight(level);
        var lowest = 0f;
        fight.Run(12f, battle =>
        {
            lowest = Math.Max(lowest, battle.Enemies[0].Y);
            return default;
        });

        Assert.That(fight.Count(What.Dived), Is.GreaterThanOrEqualTo(2));
        Assert.That(lowest, Is.GreaterThan(Fight.Wide.ShipY(480f)));
        Assert.That(fight.Count(What.ShipHit), Is.GreaterThanOrEqualTo(1), "The ship never moved, so the diver runs into it.");
    }

    [Test]
    public void TheBossTakesManyHitsAndPaysTenTimesAnEnemy()
    {
        var level = new Level(new[] { Wave.Boss(escorts: 0) }, marchSpeed: 0f, shotsPerSecond: 0f, watches: false);
        var fight = new Fight(level).Fire(60f);

        Assert.That(fight.Battle.Outcome, Is.EqualTo(Outcome.Cleared));
        Assert.That(fight.Count(What.EnemyHit), Is.EqualTo(Battle.BossHits - 1));
        Assert.That(fight.Log.Single(h => h.What == What.EnemyDown).Points, Is.EqualTo(1500));
    }

    [Test]
    public void EscortsCircleTheBossAndStayInsideTheField()
    {
        var level = new Level(new[] { Wave.Boss(escorts: 6) }, marchSpeed: 90f, shotsPerSecond: 0f, watches: false);
        foreach (var field in new[] { Fight.Wide, Fight.Tall, Fight.Short })
        {
            new Fight(level, field).Wait(3f).Run(15f, battle =>
            {
                var boss = battle.Enemies.Single(e => e.Kind == EnemyKind.Boss);
                foreach (var escort in battle.Enemies.Where(e => e.Kind == EnemyKind.Guard))
                {
                    var away = Math.Sqrt(Math.Pow(escort.X - boss.X, 2) + Math.Pow(escort.Y - boss.Y, 2));
                    Assert.That(away, Is.GreaterThan(boss.Radius + escort.Radius));
                    Assert.That(escort.X, Is.InRange(escort.Radius, field.Width - escort.Radius));
                    Assert.That(escort.Y, Is.GreaterThan(escort.Radius));
                }
                return default;
            });
        }
    }
}
