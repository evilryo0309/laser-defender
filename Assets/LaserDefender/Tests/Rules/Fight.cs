using System;
using System.Collections.Generic;
using System.Linq;
using Kit;
using LaserDefender;

/// <summary>Runs a battle the way the game does and keeps everything that happened.</summary>
public sealed class Fight
{
    public const float Tick = 1f / 120f;

    public static readonly Field Wide = Field.Fit(1920, 1080);
    public static readonly Field Tall = Field.Fit(390, 844);
    /// <summary>The same phone while the browser shows its address bar.</summary>
    public static readonly Field Short = Field.Fit(390, 664);

    /// <summary>The phone held sideways, under the bar of the page.</summary>
    public static readonly Field Low = Field.Fit(844, 346);
    /// <summary>The same, while the browser shows its address bar too.</summary>
    public static readonly Field Lowest = Field.Fit(844, 296);

    public enum Window { Wide, Tall, Short, Low, Lowest }

    public static Field In(Window window)
    {
        switch (window)
        {
            case Window.Tall: return Tall;
            case Window.Short: return Short;
            case Window.Low: return Low;
            case Window.Lowest: return Lowest;
            default: return Wide;
        }
    }

    public readonly Battle Battle;
    public readonly List<Happening> Log = new List<Happening>();

    public Fight(Level level, Field field = null, uint seed = 1) => Battle = new Battle(level, field ?? Wide, new Dice(seed));

    public Fight Run(float seconds, Func<Battle, Controls> pilot)
    {
        for (var left = seconds; left > 0f && Battle.Outcome == Outcome.Fighting; left -= Tick) Battle.Step(Tick, pilot(Battle), Log);
        return this;
    }

    public Fight Wait(float seconds) => Run(seconds, _ => default);

    public Fight Fire(float seconds) => Run(seconds, _ => new Controls(fire: true));

    public int Count(What what) => Log.Count(h => h.What == what);

    /// <summary>One enemy above the middle that neither moves nor shoots.</summary>
    public static Level Target(float shotsPerSecond = 0f, bool watches = false) =>
        new Level(new[] { new Wave(new[] { new Row(1) }) }, marchSpeed: 0f, shotsPerSecond: shotsPerSecond, watches: watches);
}
