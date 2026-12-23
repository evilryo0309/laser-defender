using System.Linq;
using LaserDefender;
using NUnit.Framework;

/// <summary>In the 2018 game a ship that never moved was safe forever. Now the wave takes aim at it.</summary>
public class StandingStillTests
{
    private static readonly float[] Places = { 0f, 0.1f, 0.25f, 0.4f, 0.5f, 0.6f, 0.75f, 0.9f, 1f };

    [Test]
    public void StandingStillLosesEveryLevelFromEveryPlace(
        [Range(0, 3)] int level, [Values] Fight.Window window, [Values] bool firing)
    {
        var field = Fight.In(window);
        foreach (var place in Places)
        foreach (var seed in Enumerable.Range(1, 12))
        {
            var fight = new Fight(Levels.All[level], field, (uint)seed);
            var x = field.ShipMin + (field.ShipMax - field.ShipMin) * place;
            fight.Run(30f, _ => new Controls(target: x, fire: firing));

            Assert.That(fight.Battle.Outcome, Is.EqualTo(Outcome.Lost), $"place {place}, seed {seed}");
        }
    }

    [Test]
    public void AWiggleOnTheSpotCountsAsStandingStill([Values] Fight.Window window)
    {
        var fight = new Fight(Levels.All[0], Fight.In(window));
        var clock = 0f;
        fight.Run(30f, _ => new Controls(steer: (clock += Fight.Tick) % 0.1f < 0.05f ? -1f : 1f));

        Assert.That(fight.Battle.Outcome, Is.EqualTo(Outcome.Lost));
    }

    [Test]
    public void MovingAwayAfterTheShotDodgesIt()
    {
        var fight = new Fight(Fight.Target(watches: true));
        while (fight.Count(What.AimedBolt) == 0) fight.Wait(Fight.Tick);

        fight.Run(1f, _ => new Controls(target: 700f));

        Assert.That(fight.Count(What.ShipHit), Is.EqualTo(0));
    }

    [Test]
    public void NotMovingAfterTheShotTakesTheHit()
    {
        var fight = new Fight(Fight.Target(watches: true));
        while (fight.Count(What.AimedBolt) == 0) fight.Wait(Fight.Tick);

        fight.Wait(1f);

        Assert.That(fight.Count(What.ShipHit), Is.EqualTo(1));
    }

    [Test]
    public void TheFirstAimOfALevelTakesLongerSoANewPlayerCanSeeItComing()
    {
        var fight = new Fight(Fight.Target(watches: true));
        float AimsFor()
        {
            var shots = fight.Count(What.AimedBolt);
            while (fight.Battle.Watch == 0f) fight.Wait(Fight.Tick);
            var from = fight.Battle.Time;
            while (fight.Count(What.AimedBolt) == shots) fight.Wait(Fight.Tick);
            return fight.Battle.Time - from;
        }

        Assert.That(AimsFor(), Is.EqualTo(1.5f).Within(0.05f));
        Assert.That(AimsFor(), Is.EqualTo(0.6f).Within(0.05f));
    }

    [Test]
    public void AShipThatKeepsMovingIsNeverAimedAt()
    {
        var fight = new Fight(Fight.Target(watches: true));
        var clock = 0f;
        fight.Run(20f, _ => new Controls(steer: (clock += Fight.Tick) % 1f < 0.5f ? -1f : 1f));

        Assert.That(fight.Count(What.AimedBolt), Is.EqualTo(0));
    }
}
