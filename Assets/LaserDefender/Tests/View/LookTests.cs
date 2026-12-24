using System;
using System.IO;
using System.Linq;
using Kit;
using LaserDefender;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>Plays a whole game with each look and draws every screen into Logs/looks, so a new look can be seen without a build.</summary>
public class LookTests
{
    private const float Frame = 1f / 60f;

    private static readonly string[] Looks = AssetDatabase.FindAssets("t:Look").Select(AssetDatabase.GUIDToAssetPath).ToArray();

    public enum Shape { Wide, Tall, Low }

    private static (int, int, float) SizeOf(Shape shape) =>
        shape == Shape.Tall ? (780, 1688, 2f) : shape == Shape.Low ? (1688, 692, 2f) : (1920, 1080, 1f);

    [Test]
    public void ALookDrawsEveryScreen([ValueSource(nameof(Looks))] string path, [Values] Shape shape, [Values] bool chinese)
    {
        var look = AssetDatabase.LoadAssetAtPath<Look>(path);
        var (width, height, ratio) = SizeOf(shape);
        var session = new Session(Levels.All, Field.Fit(width / ratio, height / ratio), seed: 7, best: 0, calm: false);
        var stage = new Stage(session, chinese ? Words.Zh : Words.En, calm: false) { Touch = shape != Shape.Wide };
        var painter = new Painter(Shader.Find("Kit/Paint"));
        var target = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
        var name = $"{look.name}-{shape.ToString().ToLowerInvariant()}-{(chinese ? "zh" : "en")}";
        try
        {
            void Shoot(string moment) => Snap(painter, look, stage, target, ratio, $"{name}-{moment}");
            void Run(float seconds, Func<Controls> controls)
            {
                for (var left = seconds; left > 0f; left -= Frame) stage.Advance(Frame, controls(), press: false);
            }

            Run(1f, () => default);
            Shoot("title");
            stage.Advance(Frame, default, press: true);
            Run(0.25f, () => default);
            Shoot("opening");
            Run(1f, () => default);
            Shoot("started");
            // A ship that sweeps and fires until it has a kill on screen, then stands still.
            while (session.Score.Now < 300) stage.Advance(Frame, new Controls(Mathf.Sin(stage.Clock * 1.4f), fire: true), press: false);
            Run(0.2f, () => default);
            Shoot("kill");
            while (session.Flow.Step == FlowStep.Playing && session.Battle.Watch < 0.7f) stage.Advance(Frame, default, press: false);
            Shoot("watched");
            session.Halt();
            Shoot("paused");
            session.Resize(shape == Shape.Tall ? Field.Fit(844, 346) : Field.Fit(390, 800));
            Shoot("turned");
            session.Resize(session.Battle.Field);
            stage.Advance(Frame, default, press: false, PauseChoice.GoOn);
            while (session.Flow.Step == FlowStep.Playing) stage.Advance(Frame, default, press: false);
            Run(1.5f, () => default);
            Shoot("lost");

            Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Lost));
        }
        finally
        {
            painter.Dispose();
            target.Release();
        }
    }

    private static void Snap(Painter painter, Look look, Stage stage, RenderTexture target, float ratio, string name)
    {
        var field = stage.Session.Battle.Field;
        RenderTexture.active = target;
        GL.Clear(true, true, Color.black);
        painter.Paint(View.Fit(target.width, target.height, field.Width, field.Height, ratio), () => look.Draw(painter, stage));
        var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        RenderTexture.active = null;
        Directory.CreateDirectory("Logs/looks");
        File.WriteAllBytes($"Logs/looks/{name}.png", picture.EncodeToPNG());

        var colors = picture.GetPixels32().Distinct().Take(20).Count();
        UnityEngine.Object.DestroyImmediate(picture);
        Assert.That(colors, Is.EqualTo(20), $"{name} is close to empty");
        Assert.That(painter.Shapes.Vertices.Any(v => float.IsNaN(v.X) || float.IsNaN(v.Y)), Is.False, name);
    }
}
