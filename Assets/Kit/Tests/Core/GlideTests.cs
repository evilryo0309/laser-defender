using Kit;
using NUnit.Framework;

public class GlideTests
{
    [Test]
    public void AGlideMovesFromWhereItIsToItsNewTarget()
    {
        var glide = new Glide(seconds: 0.7f);
        glide.To(1f);
        Assert.That(glide.Now, Is.EqualTo(0f));

        glide.Tick(0.35f);
        Assert.That(glide.Now, Is.EqualTo(0.9718f).Within(0.001f));

        glide.To(0f);
        Assert.That(glide.Now, Is.EqualTo(0.9718f).Within(0.001f));
        glide.Tick(5f);
        Assert.That(glide.Now, Is.EqualTo(0f));
    }

    [Test]
    public void AskingForTheSameTargetAgainDoesNotStartOver()
    {
        var glide = new Glide(seconds: 1f);
        glide.To(1f);
        glide.Tick(0.5f);
        glide.To(1f);
        glide.Tick(0.5f);

        Assert.That(glide.Now, Is.EqualTo(1f));
    }
}
