using System;
using System.Linq;
using Kit;
using NUnit.Framework;

public class SynthTests
{
    private static int Crossings(float[] sound) => sound.Zip(sound.Skip(1), (a, b) => a <= 0f && b > 0f).Count(up => up);

    [Test]
    public void ANoteSoundsAtItsPitch()
    {
        var sound = Synth.Render(new[] { new Note(Timbre.Sine, 0f, 1f, 440f, volume: 0.5f) }, 1f);

        Assert.That(sound.Length, Is.EqualTo(Synth.Rate));
        Assert.That(Crossings(sound), Is.InRange(437, 441));
    }

    [Test]
    public void ANoteIsSilentBeforeItsStartAndFadesOut()
    {
        var sound = Synth.Render(new[] { new Note(Timbre.Square, 0.5f, 0.25f, 200f) }, 1f);

        Assert.That(sound.Take(Synth.Rate / 2 - 1).All(v => v == 0f));
        Assert.That(sound.Skip(Synth.Rate * 5 / 8 - 200).Take(200).Max(), Is.GreaterThan(0.02f));
        Assert.That(sound.Skip(Synth.Rate * 3 / 4 + 1).All(v => v == 0f));
        Assert.That(Math.Abs(sound[Synth.Rate * 3 / 4 - 2]), Is.LessThan(0.01f));
    }

    [Test]
    public void AGlideEndsAtItsLastPitch()
    {
        var sound = Synth.Render(new[] { new Note(Timbre.Sine, 0f, 1f, 200f, to: 800f, volume: 0.5f) }, 1f);

        // 0.2 s at the start and before the fade ends: about 200 and 750 a second.
        Assert.That(Crossings(sound.Take(Synth.Rate / 5).ToArray()), Is.InRange(40, 60));
        Assert.That(Crossings(sound.Skip(Synth.Rate * 3 / 4).Take(Synth.Rate / 5).ToArray()), Is.InRange(130, 155));
    }

    [Test]
    public void ManyNotesTogetherNeverClip()
    {
        var loud = Enumerable.Range(1, 20).Select(i => new Note(Timbre.Square, 0f, 0.5f, 100f * i, volume: 1f));

        Assert.That(Synth.Render(loud, 0.5f).Max(v => Math.Abs(v)), Is.InRange(0.8f, 1f));
    }

    [Test]
    public void ALoopCarriesATailAcrossItsSeam()
    {
        var tail = new[] { new Note(Timbre.Sine, 0.9f, 0.4f, 300f) };

        Assert.That(Synth.Render(tail, 1f).Take(100).All(v => v == 0f));
        Assert.That(Synth.Render(tail, 1f, loop: true).Take(100).Max(), Is.GreaterThan(0.05f));
    }
}
