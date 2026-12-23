using Kit;
using NUnit.Framework;

public class ScoreBoardTests
{
    [Test]
    public void TheBestScoreFollowsOnlyAHigherScore()
    {
        var board = new ScoreBoard(best: 200);
        board.Add(150);
        Assert.That(board.Now, Is.EqualTo(150));
        Assert.That(board.Best, Is.EqualTo(200));
        Assert.That(board.IsRecord, Is.False);

        board.Add(150);
        Assert.That(board.Now, Is.EqualTo(300));
        Assert.That(board.Best, Is.EqualTo(300));
        Assert.That(board.IsRecord, Is.True);
    }

    [Test]
    public void GoingBackToAnEarlierScoreKeepsTheBest()
    {
        var board = new ScoreBoard(best: 0);
        board.Add(900);

        board.ReturnTo(450);

        Assert.That(board.Now, Is.EqualTo(450));
        Assert.That(board.Best, Is.EqualTo(900));
        Assert.That(board.IsRecord, Is.False);
    }
}
