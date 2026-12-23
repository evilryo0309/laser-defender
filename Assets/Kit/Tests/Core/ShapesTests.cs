using System;
using System.Linq;
using Kit;
using NUnit.Framework;

public class ShapesTests
{
    private static readonly Ink White = Ink.Hex("#FFFFFF");

    /// <summary>The area the shape covers on screen: each triangle weighted by its opacity.</summary>
    private static double Covered(Shapes shapes)
    {
        double sum = 0;
        for (var i = 0; i < shapes.Triangles.Count; i += 3)
        {
            var a = shapes.Vertices[shapes.Triangles[i]];
            var b = shapes.Vertices[shapes.Triangles[i + 1]];
            var c = shapes.Vertices[shapes.Triangles[i + 2]];
            sum += Math.Abs((b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y)) / 2.0 * (a.Ink.A + b.Ink.A + c.Ink.A) / 3.0 / 255.0;
        }
        return sum;
    }

    [Test]
    public void HexKeepsTheSheetsColor()
    {
        var amber = Ink.Hex("#E9A546");

        Assert.That(new[] { amber.R, amber.G, amber.B, amber.A }, Is.EqualTo(new byte[] { 0xE9, 0xA5, 0x46, 255 }));
        Assert.That(amber.Fade(0.5f).A, Is.EqualTo(128));
    }

    [TestCase(30f)]
    [TestCase(1250f)]
    public void ADiscCoversItsArea(float radius)
    {
        var shapes = new Shapes { Pixel = 0.5f };
        shapes.Disc(100f, 100f, radius, White);

        Assert.That(Covered(shapes), Is.EqualTo(Math.PI * radius * radius).Within(0.5).Percent);
    }

    [Test]
    public void APieCoversItsShareEvenPastHalfATurn()
    {
        var shapes = new Shapes { Pixel = 0.5f };
        shapes.Pie(0f, 0f, 50f, 0.3f, 0.3f + (float)Math.PI * 1.5f, White);

        Assert.That(Covered(shapes), Is.EqualTo(Math.PI * 2500 * 0.75).Within(1).Percent);
    }

    [Test]
    public void AShipWithANotchKeepsTheNotchOpen()
    {
        var shapes = new Shapes { Pixel = 0.1f };
        shapes.Poly(White, 0f, -62f, 50f, 34f, 0f, 14f, -50f, 34f);

        // Two triangles of base 76 (from the tip to the notch) and height 50.
        Assert.That(Covered(shapes), Is.EqualTo(3800).Within(0.5).Percent);
    }

    [Test]
    public void AnArcCoversItsLineAndAThinOneFades()
    {
        var shapes = new Shapes { Pixel = 1f };
        shapes.Arc(0f, 0f, 40f, 0f, (float)Math.PI, 4f, White);
        Assert.That(Covered(shapes), Is.EqualTo(Math.PI * 40 * 4).Within(1).Percent);

        shapes.Clear();
        shapes.Arc(0f, 0f, 40f, 0f, (float)Math.PI, 0.5f, White);
        Assert.That(Covered(shapes), Is.EqualTo(Math.PI * 40 * 0.5).Within(2).Percent);
    }

    [Test]
    public void ALineRunsBetweenItsEnds()
    {
        var shapes = new Shapes { Pixel = 0.25f };
        shapes.Line(10f, 10f, 40f, 50f, 6f, White);

        Assert.That(Covered(shapes), Is.EqualTo(300).Within(1).Percent);
    }

    [Test]
    public void APillHasRoundEnds()
    {
        var shapes = new Shapes { Pixel = 0.1f };
        shapes.Pill(10f, 10f, 10f, 44f, 6f, White);

        Assert.That(Covered(shapes), Is.EqualTo(34 * 6 + Math.PI * 9).Within(1).Percent);
        Assert.That(shapes.Vertices.Min(v => v.Y), Is.EqualTo(7f).Within(0.1f));
    }

    [Test]
    public void AMoveTurnAndScaleApplyUntilThePop()
    {
        var shapes = new Shapes { Pixel = 1f };
        shapes.Push(100f, 50f, (float)Math.PI / 2f, 2f);
        shapes.Quad(new Vertex(10f, 0f, 0f, 0f), new Vertex(11f, 0f, 1f, 0f), new Vertex(11f, 1f, 1f, 1f), new Vertex(10f, 1f, 0f, 1f), White);
        shapes.Pop();
        shapes.Quad(new Vertex(10f, 0f, 0f, 0f), new Vertex(11f, 0f, 1f, 0f), new Vertex(11f, 1f, 1f, 1f), new Vertex(10f, 1f, 0f, 1f), White);

        // Turning x by a quarter points it down, because y points down.
        Assert.That(shapes.Vertices[0].X, Is.EqualTo(100f).Within(1e-3f));
        Assert.That(shapes.Vertices[0].Y, Is.EqualTo(70f).Within(1e-3f));
        Assert.That(shapes.Vertices[4].X, Is.EqualTo(10f));
    }

    [Test]
    public void AClipCutsAQuadAndItsTexture()
    {
        var shapes = new Shapes { Pixel = 1f };
        // Keep what is left of x = 25.
        shapes.Clip(-1f, 0f, 25f);
        shapes.Quad(new Vertex(0f, 0f, 0f, 0f), new Vertex(100f, 0f, 1f, 0f), new Vertex(100f, 10f, 1f, 1f), new Vertex(0f, 10f, 0f, 1f), White);
        shapes.Unclip();

        Assert.That(Covered(shapes), Is.EqualTo(250).Within(0.01));
        Assert.That(shapes.Vertices.Max(v => v.X), Is.EqualTo(25f).Within(1e-3f));
        Assert.That(shapes.Vertices.Max(v => v.U), Is.EqualTo(0.25f).Within(1e-4f));
    }

    [Test]
    public void AClipMovesWithTheFrameItIsSetIn()
    {
        var shapes = new Shapes { Pixel = 1f };
        shapes.Push(10f, 20f, (float)Math.PI / 2f, 2f);
        // Keep y below 5 in the frame. On screen that is x above 0.
        shapes.Clip(0f, -1f, 5f);
        shapes.Quad(new Vertex(0f, 0f, 0f, 0f), new Vertex(10f, 0f, 1f, 0f), new Vertex(10f, 10f, 1f, 1f), new Vertex(0f, 10f, 0f, 1f), White);
        shapes.Pop();

        Assert.That(shapes.Vertices.Min(v => v.X), Is.EqualTo(0f).Within(1e-3f));
        Assert.That(shapes.Vertices.Max(v => v.X), Is.EqualTo(10f).Within(1e-3f));
        Assert.That(shapes.Vertices.Max(v => v.V), Is.EqualTo(0.5f).Within(1e-4f));
    }

    [Test]
    public void AQuadOutsideTheClipDrawsNothing()
    {
        var shapes = new Shapes { Pixel = 1f };
        shapes.Clip(-1f, 0f, -5f);
        shapes.Quad(new Vertex(0f, 0f, 0f, 0f), new Vertex(9f, 0f, 1f, 0f), new Vertex(9f, 9f, 1f, 1f), new Vertex(0f, 9f, 0f, 1f), White);

        Assert.That(shapes.Triangles, Is.Empty);
    }

    [Test]
    public void ANewMaterialStartsANewBatchAndKeepsTheOrder()
    {
        var shapes = new Shapes { Pixel = 1f };
        shapes.Disc(0f, 0f, 5f, White);
        shapes.Disc(9f, 0f, 5f, White);
        shapes.Use(2);
        shapes.Disc(0f, 0f, 5f, White);
        shapes.Use(0);
        shapes.Disc(0f, 0f, 5f, White);

        Assert.That(shapes.Batches.Select(b => b.Material), Is.EqualTo(new[] { 0, 2, 0 }));
        Assert.That(shapes.Batches.Sum(b => b.Count), Is.EqualTo(shapes.Triangles.Count));
        Assert.That(shapes.Batches[1].Start, Is.EqualTo(shapes.Batches[0].Count));
    }
}
