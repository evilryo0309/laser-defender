using System;
using System.Linq;
using LaserDefender;
using NUnit.Framework;

/// <summary>The other half of the standing-still rule: a player who keeps moving can win.</summary>
public class WinnableTests
{
    [Test]
    public void ACarefulPlayerUsuallyClearsEveryLevel([Range(0, 3)] int level, [Values] Fight.Window window)
    {
        var field = Fight.In(window);
        var lowest = 0f;
        var fights = Enumerable.Range(1, 20).Select(seed =>
        {
            var pilot = new CarefulPilot(field);
            return new Fight(Levels.All[level], field, (uint)seed).Run(180f, battle =>
            {
                lowest = Math.Max(lowest, battle.Enemies.Where(e => e.Ready).Select(e => e.Y + e.Radius).DefaultIfEmpty(0f).Max());
                return pilot.Fly(battle);
            });
        }).ToArray();

        var cleared = fights.Count(f => f.Battle.Outcome == Outcome.Cleared);
        var seconds = fights.Average(f => f.Battle.Time);
        TestContext.WriteLine($"level {level + 1}, {window}: {cleared} of 20 cleared, {seconds:0} s on average");
        Assert.That(cleared, Is.GreaterThanOrEqualTo(14));
        Assert.That(field.ShipLine - 36f - lowest, Is.GreaterThan(20f), "the wave has to stay clear of the ship");
    }

    /// <summary>Looks five times a second, steps out of the way of what is about to land, and otherwise lines up a shot.</summary>
    private sealed class CarefulPilot
    {
        private const float LookEvery = 0.2f;
        private const float Room = 44f;
        /// <summary>A bolt this far above or below the ship can still hit it.</summary>
        private const float Near = Ship.HitRadius + Bolt.Radius;

        private readonly Field field;
        private float nextLook;
        private float target;

        public CarefulPilot(Field field)
        {
            this.field = field;
            target = field.Width / 2f;
        }

        public Controls Fly(Battle battle)
        {
            if (battle.Time >= nextLook)
            {
                nextLook = battle.Time + LookEvery;
                target = Enumerable.Range(0, 33)
                    .Select(i => field.ShipMin + (field.ShipMax - field.ShipMin) * i / 32f)
                    .OrderBy(x => Danger(battle, x) + Distance(battle, x))
                    .First();
            }
            return new Controls(target: target, fire: true);
        }

        private float Danger(Battle battle, float x)
        {
            var ship = battle.Ship;
            var danger = battle.Watch > 0f && Math.Abs(x - ship.X) < 70f ? 2000f : 0f;
            foreach (var bolt in battle.Bolts)
            {
                float landsIn = (field.ShipY(bolt.X) - bolt.Y) / bolt.VY, near = Near / bolt.VY;
                if (landsIn < -near || landsIn > 1.1f) continue;
                var landsAt = bolt.X + bolt.VX * landsIn;
                float from = ShipAfter(landsIn - near), to = ShipAfter(landsIn + near);
                if (landsAt > Math.Min(from, to) - Room && landsAt < Math.Max(from, to) + Room) danger += 3000f / (0.3f + Math.Max(0f, landsIn));
            }
            foreach (var diver in battle.Enemies.Where(e => e.Alive && e.IsDiving && e.Y < field.Height))
                if (Math.Abs(diver.X - x) < diver.Radius + Room) danger += 4000f;
            return danger;

            float ShipAfter(float seconds) => ship.X + Math.Sign(x - ship.X) * Math.Min(Math.Abs(x - ship.X), Ship.Speed * Math.Max(0f, seconds));
        }

        private static float Distance(Battle battle, float x)
        {
            var near = battle.Enemies.Where(e => e.Alive && e.Born > 0.5f && !e.IsDiving).Select(e => Math.Abs(e.X - x)).DefaultIfEmpty(0f).Min();
            return near + Math.Abs(x - battle.Ship.X) * 0.2f;
        }
    }
}
