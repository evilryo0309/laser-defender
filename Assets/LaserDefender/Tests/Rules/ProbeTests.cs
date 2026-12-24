using System.Globalization;
using System.Threading;
using Kit;
using LaserDefender;
using NUnit.Framework;

public class ProbeTests
{
    [Test]
    public void ItWritesTheGameAsJson()
    {
        var before = Thread.CurrentThread.CurrentCulture;
        try
        {
            // A culture with a decimal comma would break the JSON.
            Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
            var session = new Session(new[] { Fight.Target() }, Fight.Wide, seed: 1, best: 0, calm: false);
            var stage = new Stage(session, Words.En, calm: false) { Touch = true };
            stage.Advance(1f / 60f, default, press: true);

            var text = Probe.Describe(stage, View.Fit(960f, 540f, 960f, 540f));

            Assert.That(text, Does.StartWith("{\"step\":\"Playing\",\"howTo\":\"Hold to fire, drag to move\",\"level\":0,\"score\":0,\"hits\":3,\"x\":480.0,\"y\":408.0,\"width\":960.0,\"height\":540.0,\"pause\":\"Off\",\"buttons\":{\"Sound\":[930,30,56,56],\"Pause\":[874,30,56,56]},"));
            Assert.That(text, Does.Match(@"""enemies"":\[\[480\.0,-?\d+\.\d\]\],""bolts"":\[\]\}$"));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = before;
        }
    }
}
