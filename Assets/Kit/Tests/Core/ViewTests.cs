using Kit;
using NUnit.Framework;

public class ViewTests
{
    [Test]
    public void AViewOfTheSameShapeShowsExactlyTheField()
    {
        var view = View.Fit(1920f, 1080f, 960f, 540f);

        Assert.That((view.Left, view.Top, view.Right, view.Bottom, view.Scale), Is.EqualTo((0f, 0f, 960f, 540f, 2f)));
    }

    [Test]
    public void AWiderScreenShowsTheSameAmountMoreOnEachSide()
    {
        var view = View.Fit(3000f, 540f, 960f, 540f);

        Assert.That((view.Left, view.Top, view.Right, view.Bottom, view.Scale), Is.EqualTo((-1020f, 0f, 1980f, 540f, 1f)));
    }

    [Test]
    public void AFingerIsFoundInTheField()
    {
        // Unity counts screen pixels from the bottom left. The field counts from the top left.
        var view = View.Fit(780f, 1688f, 390f, 844f);

        view.ToField(780f, 0f, out var x, out var y);

        Assert.That((x, y), Is.EqualTo((390f, 844f)));
    }
}
