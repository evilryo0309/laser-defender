using System;
using System.Collections.Generic;
using System.Linq;
using Kit;
using LaserDefender;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>Plays the start of a level and reads where the look puts its words.</summary>
public class HintTests
{
    private const float Frame = 1f / 60f;
    private const int PaintEvery = 3;
    private const float LevelNameIsGone = 1.9f;
    // A space has nothing in it, but the font gives it a box of two pixels.
    private const float SpaceBox = 2.5f;
    // The ring is 5 units outside the disc and 3 wide.
    private const float RingAroundEnemy = 6.5f;
    /// <summary>Seconds after which an end screen has all its words, and the score has rolled to its place.</summary>
    private const float EverythingIsThere = 1.4f;
    /// <summary>The horizon in the middle of the screen, below the ship line: its longest ticks, and the planet itself.</summary>
    private const float TicksBegin = 14f, PlanetBegins = 34f;

    private static readonly string[] Looks = AssetDatabase.FindAssets("t:Look").Select(AssetDatabase.GUIDToAssetPath).ToArray();

    /// <summary>A desktop, a small phone under the bar of the page, and a phone held sideways with and without the bar of the browser.</summary>
    public enum Shape { Desktop, Phone, Sideways, SidewaysUnderBars }

    private static (int, int) SizeOf(Shape shape)
    {
        switch (shape)
        {
            case Shape.Phone: return (360, 696);
            case Shape.Sideways: return (844, 346);
            case Shape.SidewaysUnderBars: return (844, 296);
            default: return (1440, 900);
        }
    }

    private RenderTexture target;
    private Painter painter;

    [SetUp]
    public void OpenPainter()
    {
        painter = new Painter(Shader.Find("Kit/Paint"));
        target = new RenderTexture(16, 16, 0, RenderTextureFormat.ARGB32);
        RenderTexture.active = target;
    }

    [TearDown]
    public void ClosePainter()
    {
        RenderTexture.active = null;
        painter.Dispose();
        target.Release();
    }

    [Test]
    public void TheHintIsNeverDrawnOverOtherWords(
        [ValueSource(nameof(Looks))] string path, [Values] Shape shape, [Values] bool chinese, [Values(0, 1, 2, 3)] int level,
        [Values(0f, 0.35f, 0.5f, 0.65f, 1f)] float place)
    {
        var hints = 0;
        Watch(path, shape, chinese, level, place, (words, _) =>
        {
            var hint = words.Where(IsHint).ToArray();
            if (hint.Length == 0) return;
            hints++;
            var box = Around(hint);
            Assert.That(words.Any(word => !IsHint(word) && word.Box.Overlaps(box)), Is.False, "the hint is on top of other words");
        });

        Assert.That(hints, Is.GreaterThan(0), "the hint never showed");
    }

    [Test]
    public void NoWordIsCutByTheEdgeOfTheScreen(
        [ValueSource(nameof(Looks))] string path, [Values] Shape shape, [Values] bool chinese, [Values(0f, 1f)] float place)
    {
        Watch(path, shape, chinese, 0, place, (words, view) =>
        {
            var box = Around(words);
            Assert.That(box.xMin, Is.GreaterThanOrEqualTo(view.Left), "cut on the left");
            Assert.That(box.xMax, Is.LessThanOrEqualTo(view.Right), "cut on the right");
            Assert.That(box.yMin, Is.GreaterThanOrEqualTo(view.Top), "cut at the top");
            Assert.That(box.yMax, Is.LessThanOrEqualTo(view.Bottom), "cut at the bottom");
        });
    }

    [Test]
    public void TheHintIsNeverSmallerThanSixteenPixels([ValueSource(nameof(Looks))] string path, [Values] Shape shape)
    {
        var tallest = 0f;
        Watch(path, shape, chinese: false, level: 0, place: 0.5f, (words, view) =>
        {
            foreach (var word in words.Where(IsHint)) tallest = Mathf.Max(tallest, word.Box.height / view.Pixel);
        });

        // The p of "Keep moving" is 0.75 of the size of the font, and its box has a pixel of room on each side.
        Assert.That(tallest, Is.GreaterThanOrEqualTo(13.8f));
    }

    [Test]
    public void ThePlayerReadsTheHintBeforeTheFirstAimedShot([ValueSource(nameof(Looks))] string path, [Values] Shape shape)
    {
        var (stage, read) = (default(Stage), false);
        Watch(path, shape, chinese: false, level: 0, place: 0.5f, (words, _) =>
        {
            if (!stage.Session.Battle.Bolts.Any(bolt => bolt.Aimed)) read |= words.Any(IsHint);
        }, opened => stage = opened);

        Assert.That(read, Is.True);
    }

    [Test]
    public void TheAimThatClosedOnTheShipStaysOffTheScore([ValueSource(nameof(Looks))] string path, [Values] Shape shape)
    {
        var (stage, closed) = (default(Stage), 0);
        Watch(path, shape, chinese: false, level: 0, place: 0.5f, (words, _) =>
        {
            var battle = stage.Session.Battle;
            if (battle.Watch < 0.9f) return;
            closed++;
            var score = Around(words.Where(word => word.Box.yMin > battle.Ship.Y).ToArray());
            var aim = ShapesOn(painter.Shapes).Where(IsHint).ToArray();
            Assert.That(aim, Is.Not.Empty);
            Assert.That(aim.Where(piece => piece.Box.Overlaps(score)).Select(piece => piece.Box), Is.Empty, $"the score is at {score}");
        }, opened => stage = opened);

        Assert.That(closed, Is.GreaterThan(0), "the wave never aimed");
    }

    [Test]
    public void TheNameOfTheLevelStaysClearOfTheWave(
        [ValueSource(nameof(Looks))] string path, [Values] Shape shape, [Values] bool chinese, [Values(0, 1, 2)] int level)
    {
        var stage = default(Stage);
        Watch(path, shape, chinese, level, place: 0.5f, (words, view) =>
        {
            var name = Around(words.Where(word => word.Box.yMax < view.Top + 48f * view.Unit).ToArray());
            foreach (var enemy in stage.Session.Battle.Enemies.Where(enemy => enemy.Alive && enemy.Ready && !enemy.IsDiving))
            {
                var near = new Vector2(Mathf.Clamp(enemy.X, name.xMin, name.xMax), Mathf.Clamp(enemy.Y, name.yMin, name.yMax));
                Assert.That(Vector2.Distance(near, new Vector2(enemy.X, enemy.Y)), Is.GreaterThan(enemy.Radius + RingAroundEnemy), $"the name is at {name}");
            }
        }, opened => stage = opened);
    }

    [Test]
    public void TheWaveDoesNotShineThroughTheEndOnAPhoneHeldSideways(
        [ValueSource(nameof(Looks))] string path, [Values(Shape.Sideways, Shape.SidewaysUnderBars)] Shape shape, [Values] bool chinese, [Values(0, 3)] int level)
    {
        var (width, height) = SizeOf(shape);
        var field = Field.Fit(width, height);
        var view = View.Fit(width, height, field.Width, field.Height);
        var drawing = AssetDatabase.LoadAssetAtPath<Look>(path);
        var stage = OpenAt(level, field, chinese);
        while (stage.Session.Flow.Step == FlowStep.Playing) stage.Advance(Frame, new Controls(target: field.Width / 2f), press: false);
        Assert.That(stage.Session.Flow.Step, Is.EqualTo(FlowStep.Lost));

        var screen = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
        var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
        RenderTexture.active = screen;
        try
        {
            while (stage.Session.Flow.Age < 4f)
            {
                for (var i = 0; i < 12; i++) stage.Advance(Frame, default, press: false);
                if (stage.Session.Flow.Age < LevelFlow.EndRest) continue;
                painter.Paint(view, () => drawing.Draw(painter, stage));
                var words = Around(WordsOn(painter.Shapes).Where(word => word.Box.yMin > view.Top + 48f * view.Unit && word.Box.yMax < field.ShipLine + 20f).ToArray());
                picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                Assert.That(BrightPurpleIn(picture, view, words), Is.Zero, $"the words are at {words}, {stage.Session.Flow.Age:0.0} s after the end");
            }
        }
        finally
        {
            RenderTexture.active = target;
            UnityEngine.Object.DestroyImmediate(picture);
            screen.Release();
        }
    }

    [Test]
    public void AnEndScreenIsAsEasyToReadAfterThePhoneIsTurned(
        [ValueSource(nameof(Looks))] string path, [Values] Turn turn, [Values] End end, [Values] bool chinese)
    {
        var (from, to) = turn == Turn.Upright ? (Shape.Sideways, Shape.Phone) : (Shape.Phone, Shape.Sideways);
        var drawing = AssetDatabase.LoadAssetAtPath<Look>(path);
        var turned = PlayTo(end, FieldOf(from), chinese);
        var never = PlayTo(end, FieldOf(to), chinese);
        turned.Session.Resize(FieldOf(to));

        var (step, painted) = (turned.Session.Flow.Step, 0);
        while (turned.Session.Flow.Step == step && turned.Session.Flow.Age < 4f)
        {
            foreach (var stage in new[] { turned, never })
                for (var i = 0; i < 12; i++) stage.Advance(Frame, default, press: false);
            if (turned.Session.Flow.Step != step || turned.Session.Flow.Age < EverythingIsThere) continue;
            painted++;
            Assert.That(SmallestLine(drawing, turned, to), Is.GreaterThan(SmallestLine(drawing, never, to) - 1f), "smaller than on a phone that was held this way from the start");
            CheckRoomForWords(drawing, turned, to);
        }

        Assert.That(painted, Is.GreaterThan(0), "the end screen never showed");
    }

    private void CheckRoomForWords(Look drawing, Stage stage, Shape shape)
    {
        var (all, view) = LinesOn(drawing, stage, shape);
        var lines = all.Where(line => line.yMax > view.Top + 48f * view.Unit).ToArray();
        var (field, enemies) = (stage.Session.Battle.Field, stage.Session.Battle.Enemies);
        Assert.That(lines.Where(line => line.yMax > field.ShipLine + TicksBegin && line.yMin < field.ShipLine + PlanetBegins), Is.Empty, "words on the horizon");
        // On a phone held sideways the wave is dimmed behind the words, which has a test of its own.
        if (field.Low) return;
        foreach (var enemy in enemies.Where(enemy => enemy.Alive))
            Assert.That(lines.Where(line => Gap(line, enemy) < enemy.Radius + RingAroundEnemy), Is.Empty, "words on the wave");
    }

    /// <returns>The height of the smallest line of words, in pixels of the page.</returns>
    private float SmallestLine(Look drawing, Stage stage, Shape shape)
    {
        var (lines, view) = LinesOn(drawing, stage, shape);
        return lines.Min(line => line.height) / view.Pixel;
    }

    private (IReadOnlyList<Rect>, View) LinesOn(Look drawing, Stage stage, Shape shape)
    {
        var (width, height) = SizeOf(shape);
        var field = stage.Session.Battle.Field;
        var view = View.Fit(width, height, field.Width, field.Height);
        painter.Paint(view, () => drawing.Draw(painter, stage));
        return (LinesOf(WordsOn(painter.Shapes)), view);
    }

    public enum Turn { Upright, Sideways }

    public enum End { Lost, LostToTheBoss, Cleared, Won }

    private static Stage PlayTo(End end, Field field, bool chinese)
    {
        if (end == End.Lost || end == End.LostToTheBoss)
        {
            var lost = OpenAt(end == End.Lost ? 0 : 3, field, chinese);
            while (lost.Session.Flow.Step == FlowStep.Playing) lost.Advance(Frame, new Controls(target: field.Width / 2f), press: false);
            Assert.That(lost.Session.Flow.Step, Is.EqualTo(FlowStep.Lost));
            return lost;
        }
        var won = Open(Enumerable.Repeat(Easy, end == End.Won ? 1 : 2).ToArray(), field, chinese);
        while (won.Session.Flow.Step == FlowStep.Playing) won.Advance(Frame, new Controls(target: field.Width / 2f, fire: true), press: false);
        Assert.That(won.Session.Flow.Step, Is.EqualTo(end == End.Won ? FlowStep.Won : FlowStep.Cleared));
        return won;
    }

    /// <summary>How many pixels of an area have the color of the enemy.</summary>
    private static int BrightPurpleIn(Texture2D picture, View view, Rect area)
    {
        var count = 0;
        for (var y = area.yMin; y < area.yMax; y += view.Pixel)
            for (var x = area.xMin; x < area.xMax; x += view.Pixel)
            {
                Color32 seen = picture.GetPixel((int)((x - view.Left) * view.Scale), picture.height - 1 - (int)((y - view.Top) * view.Scale));
                if (Mathf.Abs(seen.r - DialInk.Then.R) + Mathf.Abs(seen.g - DialInk.Then.G) + Mathf.Abs(seen.b - DialInk.Then.B) < 40) count++;
            }
        return count;
    }

    /// <summary>Holds the ship at a share of its way from left to right, and looks at every few frames until it is hit or the hint has had its time.</summary>
    private void Watch(string path, Shape shape, bool chinese, int level, float place, Action<IReadOnlyList<Word>, View> look, Action<Stage> opened = null)
    {
        var (width, height) = SizeOf(shape);
        var field = Field.Fit(width, height);
        var view = View.Fit(width, height, field.Width, field.Height);
        var drawing = AssetDatabase.LoadAssetAtPath<Look>(path);
        var stage = OpenAt(level, field, chinese);
        opened?.Invoke(stage);

        var controls = new Controls(target: Mathf.Lerp(field.ShipMin, field.ShipMax, place));
        for (var frame = 0; stage.Session.Flow.Step == FlowStep.Playing && stage.Session.Flow.Age < LevelNameIsGone + 1.5f; frame++)
        {
            stage.Advance(Frame, controls, press: false);
            // Until the iris is open it covers the words, and the year from the title rolls out of the score under it.
            if (frame % PaintEvery != 0 || stage.Session.Flow.Age < Dial.IrisFor) continue;
            painter.Paint(view, () => drawing.Draw(painter, stage));
            look(WordsOn(painter.Shapes), view);
        }
    }

    /// <summary>A game at the start of a level, behind levels of one harmless enemy each.</summary>
    private static Stage OpenAt(int level, Field field, bool chinese)
    {
        var stage = Open(Enumerable.Repeat(Easy, level).Append(Levels.All[level]).ToArray(), field, chinese);
        while (stage.Session.Flow.Level < level) stage.Advance(Frame, new Controls(target: field.Width / 2f, fire: true), press: false);
        return stage;
    }

    /// <summary>One harmless enemy.</summary>
    private static readonly Level Easy = new Level(new[] { new Wave(new[] { new Row(1) }) }, marchSpeed: 0f, shotsPerSecond: 0f, watches: false);

    private static Stage Open(Level[] levels, Field field, bool chinese)
    {
        var stage = new Stage(new Session(levels, field, seed: 7, best: 0, calm: false), chinese ? Words.Zh : Words.En, calm: false);
        stage.Advance(Frame, default, press: true);
        return stage;
    }

    private static Field FieldOf(Shape shape)
    {
        var (width, height) = SizeOf(shape);
        return Field.Fit(width, height);
    }

    /// <summary>One piece of text on screen, with its color.</summary>
    private readonly struct Word
    {
        public readonly Rect Box;
        public readonly Ink Ink;

        public Word(Rect box, Ink ink)
        {
            Box = box;
            Ink = ink;
        }
    }

    /// <summary>In play, only the hint is written in the color of the enemy.</summary>
    private static bool IsHint(Word word) => (word.Ink.R, word.Ink.G, word.Ink.B) == (DialInk.Then.R, DialInk.Then.G, DialInk.Then.B);

    // Every font has its own material, and material 0 holds the shapes. Two triangles make a letter.
    private static IReadOnlyList<Word> WordsOn(Shapes shapes) => PiecesOn(shapes, material => material != 0);
    private static IReadOnlyList<Word> ShapesOn(Shapes shapes) => PiecesOn(shapes, material => material == 0);

    private static IReadOnlyList<Word> PiecesOn(Shapes shapes, Func<int, bool> wanted)
    {
        var words = new List<Word>();
        foreach (var batch in shapes.Batches.Where(batch => wanted(batch.Material)))
            for (var i = batch.Start; i < batch.Start + batch.Count; i += 3)
            {
                Vertex a = shapes.Vertices[shapes.Triangles[i]], b = shapes.Vertices[shapes.Triangles[i + 1]], c = shapes.Vertices[shapes.Triangles[i + 2]];
                if (a.Ink.A == 0) continue;
                var box = Rect.MinMaxRect(Mathf.Min(a.X, b.X, c.X), Mathf.Min(a.Y, b.Y, c.Y), Mathf.Max(a.X, b.X, c.X), Mathf.Max(a.Y, b.Y, c.Y));
                if (box.width > SpaceBox || box.height > SpaceBox) words.Add(new Word(box, a.Ink));
            }
        return words;
    }

    /// <summary>The words that stand side by side, from the top of the screen to the bottom.</summary>
    private static IReadOnlyList<Rect> LinesOf(IEnumerable<Word> words)
    {
        var lines = new List<Rect>();
        foreach (var box in words.Select(word => word.Box).OrderBy(box => box.yMin))
        {
            var last = lines.Count - 1;
            if (last < 0 || box.yMin > lines[last].yMax) lines.Add(box);
            else lines[last] = Rect.MinMaxRect(Mathf.Min(lines[last].xMin, box.xMin), lines[last].yMin, Mathf.Max(lines[last].xMax, box.xMax), Mathf.Max(lines[last].yMax, box.yMax));
        }
        return lines;
    }

    private static float Gap(Rect box, Enemy enemy)
    {
        var at = new Vector2(enemy.X, enemy.Y);
        return Vector2.Distance(at, new Vector2(Mathf.Clamp(at.x, box.xMin, box.xMax), Mathf.Clamp(at.y, box.yMin, box.yMax)));
    }

    private static Rect Around(IReadOnlyCollection<Word> words) => Rect.MinMaxRect(
        words.Min(word => word.Box.xMin), words.Min(word => word.Box.yMin), words.Max(word => word.Box.xMax), words.Max(word => word.Box.yMax));
}
