using Kit;
using UnityEngine;

namespace LaserDefender
{
    /// <summary>
    /// Look 1, the dial: the round date dial of the portfolio site is the planet under the ship. Amber is the player and
    /// what the player did. Bright purple is the enemy.
    /// </summary>
    [CreateAssetMenu(menuName = "Looks/Dial")]
    public sealed class DialLook : Look
    {
        private const float Down = Mathf.PI / 2f;
        private const float PlanetGap = 34f;
        private const float LevelNameFor = 1.9f;
        private const float HintMargin = 12f;

        [Tooltip("Anybody, 118% wide: the score and English titles.")]
        [SerializeField] private Font wide;
        [Tooltip("Anybody, 100% wide: the points at a hit.")]
        [SerializeField] private Font narrow;
        [SerializeField] private Font serif;
        [SerializeField] private Font sans;

        public override void Draw(Painter painter, Stage stage)
        {
            var frame = new DialFrame(painter, stage);
            painter.Shapes.Push(frame.ShakeX, frame.ShakeY);
            DrawSky(frame);
            DrawPlanet(frame);
            DrawShots(frame);
            foreach (var effect in stage.Effects) DrawBehind(frame, effect);
            if (frame.ShowsWave)
                foreach (var enemy in frame.Battle.Enemies) DrawEnemy(frame, enemy);
            DrawShip(frame);
            foreach (var effect in stage.Effects) DrawInFront(frame, effect);
            painter.Shapes.Pop();

            if (frame.Field.Low && frame.Flow.Step == FlowStep.Lost) DimWave(frame);
            DrawStatus(frame);
            DrawWords(frame);
            DrawIris(frame);
            DrawButtons(frame);
        }

        /// <summary>What every part of one frame needs.</summary>
        private readonly struct DialFrame
        {
            public readonly Painter Painter;
            public readonly Stage Stage;
            public readonly float ShakeX, ShakeY;

            public DialFrame(Painter painter, Stage stage)
            {
                Painter = painter;
                Stage = stage;
                ShakeX = Mathf.Sin(stage.Clock * 95f) * 7f * stage.Shake;
                ShakeY = Mathf.Cos(stage.Clock * 71f) * 7f * stage.Shake;
            }

            public Shapes Shapes => Painter.Shapes;
            public View View => Painter.View;
            public LevelFlow Flow => Stage.Session.Flow;
            public Battle Battle => Stage.Session.Battle;
            public Field Field => Battle.Field;
            public Words Words => Stage.Words;

            public float Middle => Field.Width / 2f;
            public float Radius => Field.PlanetRadius;
            public float Rim => Field.ShipLine + PlanetGap;
            public float Center => Rim + Radius;

            /// <summary>What the words are laid out in, so they are never too small to read.</summary>
            public float Unit => View.Unit;

            /// <summary>The title of a phone held sideways has room for the words or for the wave.</summary>
            public bool ShowsWave => !(Field.Low && Flow.Step == FlowStep.Title);

            /// <summary>Where the words go: between the lowest enemy and the ship.</summary>
            public float WordsY => Field.Low ? LowWordsY : Field.ShipLine - (Field.Tall ? 142f : 90f) * Unit;

            private float LowWordsY
            {
                get
                {
                    switch (Flow.Step)
                    {
                        // The wave is still there, and the ship is not.
                        case FlowStep.Lost: return Field.LowWaveEnds + 35f * Unit;
                        case FlowStep.Won: return Field.ShipLine - 90f * Unit;
                        case FlowStep.Cleared: return Field.ShipLine - 66f * Unit;
                        default: return Field.ShipLine - 76f * Unit;
                    }
                }
            }
        }

        private static void DrawSky(in DialFrame frame)
        {
            var (shapes, view) = (frame.Shapes, frame.View);
            shapes.Poly(DialInk.Night, view.Left - 9f, view.Top - 9f, view.Right + 9f, view.Top - 9f, view.Right + 9f, view.Bottom + 9f, view.Left - 9f, view.Bottom + 9f);
            foreach (var up in new[] { 150f, 290f, 430f, 570f })
                shapes.Ring(frame.Middle, frame.Center, frame.Radius + up, 1f, DialInk.Orbit);

            float width = view.Right - view.Left, height = view.Bottom - view.Top;
            var time = frame.Stage.Calm ? 0f : frame.Battle.Time;
            for (var i = 0; i < 34; i++)
            {
                var near = i % 3 == 0;
                var y = Mathf.Repeat(Curve.Scatter(i, 2) + time / (near ? 3.5f : 7f), 1f);
                shapes.Disc(view.Left + Curve.Scatter(i) * width, view.Top + y * height, near ? 1.2f : 1.5f, near ? DialInk.Tick : DialInk.Orbit);
            }
        }

        // Amber climbs over the planet as the waves fall, and the digits turn dark where it has passed.
        private void DrawPlanet(in DialFrame frame)
        {
            var shapes = frame.Shapes;
            float x = frame.Middle, y = frame.Center, radius = frame.Radius;
            var progress = frame.Stage.Progress;
            var half = Mathf.Asin(Mathf.Min(1f, frame.Field.Width * 0.5f / radius));
            // Before the first hit the hand waits out of sight, past the lower corner of the screen.
            var corner = Mathf.Asin(Mathf.Min(1f, (frame.Middle - frame.View.Left + 12f) / (radius - (frame.View.Bottom - frame.Rim))));
            var edge = Dial.Up - half + progress * half * 2f - Mathf.Max(0f, corner - half) * (1f - Curve.Smooth(progress * 20f));

            shapes.Disc(x, y, radius, DialInk.Disc);
            shapes.Pie(x, y, radius, Dial.Up - half - 0.5f, edge, DialInk.Now);

            float normalX = Mathf.Sin(edge), normalY = -Mathf.Cos(edge), offset = -(normalX * x + normalY * y);
            shapes.Clip(-normalX, -normalY, -offset);
            DrawScore(frame, DialInk.Light);
            shapes.Unclip();
            shapes.Clip(normalX, normalY, offset);
            DrawScore(frame, DialInk.OnNow);
            shapes.Unclip();

            shapes.Ring(x, y, radius + 9f, 1.5f, DialInk.Tick);
            for (var i = -30; i <= 30; i++)
                Dial.TickMark(shapes, x, y, Dial.Up + i * half / 26f, radius + 9f, radius + (i % 5 == 0 ? 20f : 14f), 1.5f, DialInk.Tick);
            Dial.TickMark(shapes, x, y, edge, radius - 200f, radius + 20f, 3f, DialInk.Light);
        }

        private void DrawScore(in DialFrame frame, Ink ink)
        {
            var y = frame.Rim + (frame.Field.Height - frame.Rim) * 0.53f;
            Dial.Digits(frame.Painter, wide, frame.Stage.Digits, frame.Middle, y, frame.Field.Tall ? 78f : frame.Field.Low ? 34f : 62f, frame.Field.Width - 30f, ink);
        }

        private static void DrawShots(in DialFrame frame)
        {
            var shapes = frame.Shapes;
            foreach (var shot in frame.Battle.Shots) shapes.Pill(shot.X, shot.Y - 1f, shot.X, shot.Y + 33f, 6f, DialInk.Light);
            foreach (var bolt in frame.Battle.Bolts)
            {
                if (bolt.Aimed) shapes.Line(bolt.X - bolt.VX * 0.09f, bolt.Y - bolt.VY * 0.09f, bolt.X, bolt.Y, 3f, DialInk.Then);
                shapes.Disc(bolt.X, bolt.Y, Bolt.Radius * frame.Field.Small, DialInk.Then);
                shapes.Disc(bolt.X, bolt.Y, 3f * frame.Field.Small, DialInk.Night);
            }
        }

        private static void DrawBehind(in DialFrame frame, in Moment<Happening> effect)
        {
            var at = effect.What;
            switch (at.What)
            {
                case What.EnemyHit:
                    Dial.Hit(frame.Shapes, at.X, at.Y, effect.Age);
                    break;
                case What.EnemyDown:
                    Dial.Burst(frame.Shapes, at.X, at.Y, effect.Age, ScaleOf(at) * frame.Field.Small, DialInk.Now);
                    break;
                case What.ShipHit:
                    Dial.Burst(frame.Shapes, at.X, at.Y, effect.Age, 0.8f * frame.Field.Small, DialInk.Then);
                    break;
                case What.ShipDown:
                    Dial.Burst(frame.Shapes, at.X, at.Y, effect.Age, 1.7f * frame.Field.Small, DialInk.Then);
                    break;
            }
        }

        private void DrawInFront(in DialFrame frame, in Moment<Happening> effect)
        {
            var at = effect.What;
            var age = effect.Age;
            if (at.What == What.ShipDown && !frame.Stage.Calm)
                Dial.Shards(frame.Shapes, at.X, at.Y, age, effect.Number, 30f, 1.2f * frame.Field.Small, DialInk.Now);
            if (at.What != What.EnemyDown) return;
            if (!frame.Stage.Calm) Dial.Shards(frame.Shapes, at.X, at.Y, age, effect.Number, frame.Field.EnemyRadius, ScaleOf(at) * frame.Field.Small, DialInk.Then);
            if (age < 0.09f || age > 0.85f) return;
            var ink = DialInk.Light.Fade(1f - Curve.Seg(age, 0.65f, 0.85f));
            frame.Painter.Text(narrow, "+" + at.Points, at.X, at.Y + 9f - 14f * Curve.Out(Curve.Seg(age, 0.09f, 0.85f)), 26f * Mathf.Sqrt(ScaleOf(at)), ink);
        }

        private static float ScaleOf(in Happening down) => down.Points == Battle.BossPoints ? 2.2f : 1f;

        private static void DrawEnemy(in DialFrame frame, Enemy enemy)
        {
            if (!enemy.Alive || enemy.Born <= 0f) return;
            var shapes = frame.Shapes;
            var shiver = enemy.Dive < 0f && !frame.Stage.Calm ? Mathf.Sin(frame.Stage.Clock * 70f) * 3f : 0f;
            if (enemy.Dive > 0f && enemy.Y > 0f)
                for (var i = 3; i > 0; i--)
                    shapes.Disc(enemy.X, enemy.Y - i * 24f, enemy.Radius * (1f - i * 0.24f), DialInk.ThenDark.Fade(0.75f - i * 0.17f));
            var pop = enemy.SinceHit < 0.1f && !frame.Stage.Calm ? enemy.Kind == EnemyKind.Boss ? 1.03f : 1.14f : 1f;
            shapes.Push(enemy.X + shiver, enemy.Y, 0f, Curve.Out(enemy.Born) * pop);
            if (enemy.Kind == EnemyKind.Boss) DrawBossRim(frame, enemy);
            else shapes.Ring(0f, 0f, enemy.Radius + 5f, 3f, DialInk.ThenDark);
            DrawFace(frame, enemy);
            shapes.Pop();
        }

        // An enemy is a disc with a mouth. The hit it survives takes half of it away.
        private static void DrawFace(in DialFrame frame, Enemy enemy)
        {
            var shapes = frame.Shapes;
            var r = enemy.Radius;
            var beat = Mathf.Sin((frame.Battle.Time / 1.4f + enemy.Index * 0.13f) * Dial.Turn);
            var boss = enemy.Kind == EnemyKind.Boss;
            var mouth = boss ? 0.3f + 0.04f * beat + 0.75f * Curve.Smooth(frame.Battle.Charge) : 0.36f + 0.14f * beat;
            var gone = !boss && enemy.HitsLeft < enemy.Hits ? Curve.Out(enemy.SinceHit / 0.35f) : 0f;
            var ink = enemy.SinceHit < 0.07f ? DialInk.Light : DialInk.Then;

            shapes.Disc(0f, 0f, r, DialInk.ThenDark);
            shapes.Pie(0f, 0f, r, Down + mouth, Down + Dial.Turn - mouth - gone * (Mathf.PI - mouth), ink);
            DrawEye(shapes, -r, r, ink);
            if (gone < 0.5f) DrawEye(shapes, r, r, ink);
        }

        private static void DrawEye(Shapes shapes, float side, float r, Ink lid)
        {
            shapes.Disc(side * 0.34f, -r * 0.24f, r * 0.21f, DialInk.Night);
            shapes.Poly(lid, side * 0.62f, -r * 0.62f, side * 0.1f, -r * 0.62f, side * 0.1f, -r * 0.13f, side * 0.62f, -r * 0.42f);
        }

        // The boss is a dial of its own: its rim is a clock that runs out as it is hit.
        private static void DrawBossRim(in DialFrame frame, Enemy boss)
        {
            var shapes = frame.Shapes;
            var rim = boss.Radius + 9f;
            shapes.Ring(0f, 0f, rim, 5f, DialInk.ThenDark);
            shapes.Arc(0f, 0f, rim, Dial.Up, Dial.Up + Dial.Turn * boss.HitsLeft / boss.Hits, 5f, DialInk.Then);
            var turn = frame.Battle.Time * 0.2f;
            for (var i = 0; i < 24; i++)
                Dial.TickMark(shapes, 0f, 0f, turn + i / 24f * Dial.Turn, rim + 6f, rim + (i % 6 == 0 ? 14f : 10f), 1.5f, DialInk.Tick);
        }

        private static void DrawShip(in DialFrame frame)
        {
            var ship = frame.Battle.Ship;
            if (!ship.Alive) return;
            var shapes = frame.Shapes;
            var small = frame.Field.Small;
            var kick = 1f - Curve.Clamp01(ship.SinceShot / 0.16f);
            shapes.Push(ship.X, ship.Y + kick * 7f, ship.Drift * 0.3f);
            DrawDart(shapes, frame.Field.Tall ? 60f : frame.Field.Low ? 44f : 58f, DialInk.Now, DialInk.Light);
            if (kick > 0f) shapes.Arc(0f, -29f, 14f + 16f * (1f - kick), Mathf.PI * 1.1f, Mathf.PI * 1.9f, 4f * kick, DialInk.Light);
            shapes.Pop();

            if (ship.SafeFor > 0f)
                shapes.Arc(ship.X, ship.Y, 42f * small, Dial.Up, Dial.Up + Dial.Turn * ship.SafeFor / Ship.SafeAfterHit, 3f, DialInk.Now);
            var watch = frame.Battle.Watch;
            if (watch <= 0f || frame.Flow.Step != FlowStep.Playing) return;
            // The wave's aim closes like the hand of a clock.
            var reach = Curve.Mix(74f, 48f, Curve.Out(watch)) * small;
            shapes.Ring(ship.X, ship.Y, reach, 1.5f, DialInk.ThenDark);
            shapes.Arc(ship.X, ship.Y, reach, Dial.Up, Dial.Up + Dial.Turn * watch, 4f, DialInk.Then);
            for (var i = 0; i < 4; i++) Dial.TickMark(shapes, ship.X, ship.Y, i / 4f * Dial.Turn, reach - 6f * small, reach + 8f * small, 3f, DialInk.Then);
        }

        private static void DrawDart(Shapes shapes, float size, Ink ink, Ink spine)
        {
            shapes.Poly(ink, 0f, -size * 0.62f, size * 0.5f, size * 0.34f, 0f, size * 0.14f, -size * 0.5f, size * 0.34f);
            shapes.Poly(spine, 0f, -size * 0.62f, size * 0.11f, size * 0.17f, 0f, size * 0.14f, -size * 0.11f, size * 0.17f);
        }

        private void DrawStatus(in DialFrame frame)
        {
            if (frame.Flow.Step == FlowStep.Title) return;
            var (view, unit) = (frame.View, frame.Unit);
            for (var i = 0; i < Ship.Hits; i++)
            {
                var left = i < frame.Battle.Ship.HitsLeft;
                frame.Shapes.Push(view.Left + (26f + i * 24f) * unit, view.Top + 30f * unit);
                DrawDart(frame.Shapes, 20f * unit, left ? DialInk.Now : DialInk.ThenDark, left ? DialInk.Light : DialInk.ThenDark);
                frame.Shapes.Pop();
            }
            var level = frame.Flow.Level;
            Body(frame, string.Format(frame.Words.Level, level + 1) + "  " + frame.Words.LevelNames[level], frame.Middle, view.Top + (frame.Field.Low ? 26f : 31f) * unit, 15f * unit, DialInk.Light.Fade(0.75f));
        }

        private void DrawWords(in DialFrame frame)
        {
            var (words, age, y) = (frame.Words, frame.Flow.Age, frame.WordsY);
            switch (frame.Flow.Step)
            {
                case FlowStep.Title:
                    DrawTitle(frame);
                    return;
                case FlowStep.Playing:
                    if (age < LevelNameFor) Title(frame, words.LevelNames[frame.Flow.Level], y, frame.Field.Low ? 36f : 46f, age - 0.25f, DialInk.Light.Fade(1f - Curve.Seg(age, 1.5f, LevelNameFor)));
                    else if (frame.Battle.Watch > 0f) DrawHint(frame);
                    return;
                case FlowStep.Cleared:
                    Title(frame, words.Cleared, y, frame.Field.Low ? 36f : 54f, age - 0.5f, DialInk.Light);
                    if (age > 0.8f) Points(frame, y + (frame.Field.Low ? 28f : 40f) * frame.Unit);
                    return;
                case FlowStep.Lost:
                    DrawEnd(frame, words.Lost, words.TryAgain);
                    return;
                case FlowStep.Won:
                    DrawEnd(frame, words.Won, words.PlayAgain);
                    return;
            }
        }

        /// <summary>Over the ship, but never past the side of the screen.</summary>
        private void DrawHint(in DialFrame frame)
        {
            var size = 16f * frame.Unit;
            var (text, view, ship) = (frame.Words.KeepMoving, frame.View, frame.Battle.Ship);
            var room = frame.Painter.Measure(sans, text, size) / 2f + HintMargin * frame.Unit;
            Body(frame, text, Mathf.Clamp(ship.X, view.Left + room, view.Right - room), ship.Y - 84f * frame.Unit, size, DialInk.Then);
        }

        private void DrawTitle(in DialFrame frame)
        {
            var (words, field, x, unit) = (frame.Words, frame.Field, frame.Middle, frame.Unit);
            var small = frame.View.AtLeast(15f, 16f);
            var start = field.ShipLine - (field.Tall ? 128f : field.Low ? 72f : 78f) * unit;
            if (field.Tall)
            {
                for (var i = 0; i < Words.NameLines.Count; i++) frame.Painter.Text(wide, Words.NameLines[i], x, start - 142f * unit + i * 50f, 55f, DialInk.Light);
                Body(frame, words.Subtitle, x, start - 58f * unit, small, DialInk.Then);
            }
            else
            {
                frame.Painter.Text(wide, Words.Name, x, start - (field.Low ? 68f : 72f) * unit, field.Low ? 44f : 62f, DialInk.Light);
                Body(frame, words.Subtitle, x, start - (field.Low ? 39f : 42f) * unit, 16f * unit, DialInk.Then);
            }
            Headline(frame, words.Start, x, start, 28f, DialInk.Now);
            Body(frame, frame.Stage.HowTo, x, start + (field.Low ? 24f : 28f) * unit, small, DialInk.Light.Fade(0.8f));
        }

        private void DrawEnd(in DialFrame frame, string title, string again)
        {
            var (words, age, y, x, unit, low) = (frame.Words, frame.Flow.Age, frame.WordsY, frame.Middle, frame.Unit, frame.Field.Low);
            var score = frame.Stage.Session.Score;
            Title(frame, title, low ? y : y - 22f * unit, low ? 36f : 54f, age - 0.5f, DialInk.Light);
            if (age < LevelFlow.EndRest) return;
            Body(frame, score.IsRecord ? words.Record : words.Best + "  " + score.Best, x, y + (low ? 26f : 8f) * unit, 16f * unit, score.IsRecord ? DialInk.Now : DialInk.Light.Fade(0.8f));
            Headline(frame, again, x, y + (low ? 58f : 48f) * unit, low ? 24f : 26f, DialInk.Now);
        }

        /// <summary>Night over the wave. A phone held sideways has no room for the words under it.</summary>
        private static void DimWave(in DialFrame frame)
        {
            var view = frame.View;
            float left = view.Left - 9f, top = view.Top - 9f, right = view.Right + 9f, bottom = frame.Field.ShipLine + 12f;
            frame.Shapes.Poly(DialInk.Night.Fade(0.88f * Curve.Seg(frame.Flow.Age, 0.3f, 0.8f)), left, top, right, top, right, bottom, left, bottom);
        }

        private void Points(in DialFrame frame, float y)
        {
            frame.Painter.Text(narrow, "+" + frame.Battle.Ship.HitsLeft * Session.PointsPerHitLeft, frame.Middle, y, 26f, DialInk.Now);
        }

        /// <summary>A headline that rises into place.</summary>
        private void Title(in DialFrame frame, string text, float baseline, float size, float age, Ink ink)
        {
            if (age <= 0f) return;
            var share = frame.Stage.Calm ? 1f : Curve.Out(age / 0.6f);
            Headline(frame, text, frame.Middle, baseline + (1f - share) * 26f, size, ink.Fade(share * ink.A / 255f));
        }

        private void Headline(in DialFrame frame, string text, float x, float baseline, float size, Ink ink) =>
            frame.Painter.Text(frame.Words.Chinese ? serif : wide, text, x, baseline, frame.Words.Chinese ? size : size * 0.8f, ink);

        private void Body(in DialFrame frame, string text, float x, float baseline, float size, Ink ink) =>
            frame.Painter.Text(sans, text, x, baseline, size, ink);

        private static void DrawIris(in DialFrame frame)
        {
            var (flow, ship) = (frame.Flow, frame.Battle.Ship);
            if (frame.Stage.Calm || flow.Step != FlowStep.Title && flow.Step != FlowStep.Playing) return;
            Dial.Iris(frame.Painter, ship.X, ship.Y, flow.Age / Dial.IrisFor);
        }

        private void DrawButtons(in DialFrame frame)
        {
            var (session, words, stage) = (frame.Stage.Session, frame.Words, frame.Stage);
            var panel = new PausePanel(frame.Painter, words.Chinese ? serif : wide, sans, words.Chinese);
            if (session.Pause.IsOn) panel.Screen(PauseScreen.Lay(session.Pause, words.Pause, frame.View), stage.PauseDown);
            else if (session.CanPause) panel.PauseButton();
            panel.SoundButton(stage.Muted);
        }
    }
}
