using Kit;
using NUnit.Framework;

public class LevelFlowTests
{
    private static LevelFlow Playing(int levels = 3)
    {
        var flow = new LevelFlow(levels);
        flow.Tick(1f);
        flow.Press();
        return flow;
    }

    [Test]
    public void APressOnTheTitleStartsTheFirstLevel()
    {
        var flow = new LevelFlow(3);
        Assert.That(flow.Step, Is.EqualTo(FlowStep.Title));

        Assert.That(flow.Press(), Is.True);

        Assert.That(flow.Step, Is.EqualTo(FlowStep.Playing));
        Assert.That(flow.Level, Is.EqualTo(0));
    }

    [Test]
    public void AClearedLevelLeadsToTheNextByItself()
    {
        var flow = Playing();
        flow.Clear();
        Assert.That(flow.Step, Is.EqualTo(FlowStep.Cleared));

        flow.Tick(LevelFlow.ClearedFor - 0.1f);
        Assert.That(flow.Step, Is.EqualTo(FlowStep.Cleared));

        flow.Tick(0.2f);
        Assert.That(flow.Step, Is.EqualTo(FlowStep.Playing));
        Assert.That(flow.Level, Is.EqualTo(1));
    }

    [Test]
    public void ClearingTheLastLevelWinsAndAPressGoesBackToTheTitle()
    {
        var flow = Playing(levels: 1);
        flow.Clear();
        Assert.That(flow.Step, Is.EqualTo(FlowStep.Won));

        flow.Tick(60f);
        Assert.That(flow.Step, Is.EqualTo(FlowStep.Won));

        flow.Press();
        Assert.That(flow.Step, Is.EqualTo(FlowStep.Title));
    }

    [Test]
    public void ALostLevelStartsAgainOnAPress()
    {
        var flow = Playing();
        flow.Clear();
        flow.Tick(LevelFlow.ClearedFor);
        flow.Lose();
        Assert.That(flow.Step, Is.EqualTo(FlowStep.Lost));

        flow.Tick(1f);
        flow.Press();

        Assert.That(flow.Step, Is.EqualTo(FlowStep.Playing));
        Assert.That(flow.Level, Is.EqualTo(1));
    }

    [Test]
    public void AnEndScreenIgnoresAPressThatWasMeantForTheFight()
    {
        var flow = Playing();
        flow.Lose();
        flow.Tick(LevelFlow.EndRest / 2f);

        Assert.That(flow.Press(), Is.False);
        Assert.That(flow.Step, Is.EqualTo(FlowStep.Lost));
    }

    [Test]
    public void ReportsFromAFightThatIsOverChangeNothing()
    {
        var flow = Playing();
        flow.Lose();
        flow.Clear();
        Assert.That(flow.Step, Is.EqualTo(FlowStep.Lost));

        var title = new LevelFlow(3);
        title.Lose();
        Assert.That(title.Step, Is.EqualTo(FlowStep.Title));
    }

    [Test]
    public void ALevelCanStartAgainBeforeItEnds()
    {
        var flow = Playing();
        flow.Clear();
        flow.Tick(LevelFlow.ClearedFor);
        flow.Tick(5f);

        flow.Restart();

        Assert.That((flow.Step, flow.Level, flow.Age), Is.EqualTo((FlowStep.Playing, 1, 0f)));
    }

    [Test]
    public void AClearedLevelThatStartsAgainIsTheSameLevel()
    {
        var flow = Playing();
        flow.Clear();

        flow.Restart();

        Assert.That((flow.Step, flow.Level), Is.EqualTo((FlowStep.Playing, 0)));
    }

    [Test]
    public void ALevelCanBeLeftForTheTitle()
    {
        var flow = Playing();
        flow.Tick(5f);

        flow.Leave();

        Assert.That((flow.Step, flow.Age), Is.EqualTo((FlowStep.Title, 0f)));
    }
}
