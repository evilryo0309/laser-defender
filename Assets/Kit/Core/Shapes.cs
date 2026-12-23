using System;
using System.Collections.Generic;

namespace Kit
{
    public struct Vertex
    {
        // The painter hands these to the graphics card as they are, so the order matters. Unity wants a depth too.
        public float X, Y, Z;
        public Ink Ink;
        public float U, V;

        public Vertex(float x, float y, float u, float v)
        {
            X = x;
            Y = y;
            Z = 0f;
            U = u;
            V = v;
            Ink = default;
        }
    }

    public struct Batch
    {
        public int Material, Start, Count;
    }

    /// <summary>
    /// Turns circles, arcs and polygons into triangles, in the order they are drawn. Every edge fades out over one
    /// pixel, so it is smooth on any screen without the help of the graphics card. Y points down.
    /// </summary>
    public sealed class Shapes
    {
        private const float Turn = (float)(Math.PI * 2.0);
        /// <summary>How far a drawn edge may stay from the true circle, in pixels.</summary>
        private const float Error = 0.12f;

        private struct Frame
        {
            public float X, Y, Cos, Sin, Scale;
        }

        private readonly List<Vertex> vertices = new List<Vertex>();
        private readonly List<int> triangles = new List<int>();
        private readonly List<Batch> batches = new List<Batch>();
        private readonly Stack<Frame> frames = new Stack<Frame>();
        private readonly List<(float a, float b, float c)> clips = new List<(float, float, float)>();
        private readonly List<float> path = new List<float>();
        private List<Vertex> cut = new List<Vertex>(), rest = new List<Vertex>();
        private Frame frame = new Frame { Cos = 1f, Scale = 1f };
        private int material;

        public List<Vertex> Vertices => vertices;
        public List<int> Triangles => triangles;
        public IReadOnlyList<Batch> Batches => batches;

        /// <summary>Size of one screen pixel, in drawing units.</summary>
        public float Pixel { get; set; } = 1f;

        private float LocalPixel => Pixel / frame.Scale;

        public void Clear()
        {
            vertices.Clear();
            triangles.Clear();
            batches.Clear();
            frames.Clear();
            clips.Clear();
            frame = new Frame { Cos = 1f, Scale = 1f };
            material = 0;
        }

        public void Use(int nextMaterial) => material = nextMaterial;

        public void Push(float x, float y, float turn = 0f, float scale = 1f)
        {
            frames.Push(frame);
            Move(x, y, out var movedX, out var movedY);
            float cos = (float)Math.Cos(turn), sin = (float)Math.Sin(turn);
            frame = new Frame
            {
                X = movedX,
                Y = movedY,
                Cos = frame.Cos * cos - frame.Sin * sin,
                Sin = frame.Sin * cos + frame.Cos * sin,
                Scale = Math.Max(1e-4f, frame.Scale * scale),
            };
        }

        public void Pop() => frame = frames.Pop();

        /// <summary>Until its <see cref="Unclip"/>, quads keep only the side where a*x + b*y + c is not negative.</summary>
        public void Clip(float a, float b, float c)
        {
            float turnedA = (a * frame.Cos - b * frame.Sin) / frame.Scale, turnedB = (a * frame.Sin + b * frame.Cos) / frame.Scale;
            clips.Add((turnedA, turnedB, c - turnedA * frame.X - turnedB * frame.Y));
        }

        public void Unclip() => clips.RemoveAt(clips.Count - 1);

        public void Disc(float x, float y, float radius, Ink ink)
        {
            if (radius <= 0f) return;
            path.Clear();
            AddRim(x, y, radius, 0f, Turn, false);
            Fill(ink);
        }

        public void Pie(float x, float y, float radius, float from, float to, Ink ink)
        {
            if (radius <= 0f || to <= from) return;
            if (to - from >= Turn)
            {
                Disc(x, y, radius, ink);
                return;
            }
            path.Clear();
            path.Add(x);
            path.Add(y);
            AddRim(x, y, radius, from, to, true);
            Fill(ink);
        }

        /// <summary>A polygon as x, y pairs. Its first corner must see every other corner.</summary>
        public void Poly(Ink ink, params float[] corners)
        {
            path.Clear();
            path.AddRange(corners);
            Fill(ink);
        }

        public void Line(float x1, float y1, float x2, float y2, float width, Ink ink)
        {
            float dx = x2 - x1, dy = y2 - y1, length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length <= 0f || width <= 0f) return;
            float nx = -dy / length * width / 2f, ny = dx / length * width / 2f;
            path.Clear();
            path.Add(x1 + nx); path.Add(y1 + ny);
            path.Add(x2 + nx); path.Add(y2 + ny);
            path.Add(x2 - nx); path.Add(y2 - ny);
            path.Add(x1 - nx); path.Add(y1 - ny);
            Fill(ink);
        }

        /// <summary>A line with round ends. The ends are centered on the two points.</summary>
        public void Pill(float x1, float y1, float x2, float y2, float width, Ink ink)
        {
            if (width <= 0f) return;
            var along = (float)Math.Atan2(y2 - y1, x2 - x1);
            path.Clear();
            AddRim(x2, y2, width / 2f, along - Turn / 4f, along + Turn / 4f, true);
            AddRim(x1, y1, width / 2f, along + Turn / 4f, along + Turn * 3f / 4f, true);
            Fill(ink);
        }

        public void Ring(float x, float y, float radius, float width, Ink ink) => Arc(x, y, radius, 0f, Turn, width, ink);

        public void Arc(float x, float y, float radius, float from, float to, float width, Ink ink)
        {
            if (width <= 0f || radius <= 0f || to <= from) return;
            // A line thinner than a pixel is drawn one pixel wide and fainter.
            if (width < LocalPixel)
            {
                ink = ink.Fade(width / LocalPixel);
                width = LocalPixel;
            }
            var half = LocalPixel / 2f;
            float outer = radius + width / 2f, inner = Math.Max(0f, radius - width / 2f);
            var clear = ink.Fade(0f);
            var steps = Steps(outer, to - from);
            var start = vertices.Count;
            for (var i = 0; i <= steps; i++)
            {
                var angle = from + (to - from) * i / steps;
                float cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle);
                Add(x + cos * (outer + half), y + sin * (outer + half), clear);
                Add(x + cos * (outer - half), y + sin * (outer - half), ink);
                Add(x + cos * (inner + half), y + sin * (inner + half), ink);
                Add(x + cos * Math.Max(0f, inner - half), y + sin * Math.Max(0f, inner - half), clear);
            }
            for (var i = 0; i < steps; i++)
            for (var band = 0; band < 3; band++)
            {
                var at = start + i * 4 + band;
                Triangle(at, at + 1, at + 4);
                Triangle(at + 1, at + 5, at + 4);
            }
        }

        /// <summary>A textured quad, cut by the current clips.</summary>
        public void Quad(Vertex a, Vertex b, Vertex c, Vertex d, Ink ink)
        {
            cut.Clear();
            cut.Add(Place(a, ink));
            cut.Add(Place(b, ink));
            cut.Add(Place(c, ink));
            cut.Add(Place(d, ink));
            foreach (var (ca, cb, cc) in clips) Cut(ca, cb, cc);
            var start = vertices.Count;
            vertices.AddRange(cut);
            for (var i = 2; i < cut.Count; i++) Triangle(start, start + i - 1, start + i);
        }

        private void Cut(float a, float b, float c)
        {
            rest.Clear();
            for (var i = 0; i < cut.Count; i++)
            {
                Vertex from = cut[i], to = cut[(i + 1) % cut.Count];
                float before = a * from.X + b * from.Y + c, after = a * to.X + b * to.Y + c;
                if (before >= 0f) rest.Add(from);
                if (before >= 0f == after >= 0f) continue;
                var share = before / (before - after);
                rest.Add(new Vertex(
                    Curve.Mix(from.X, to.X, share), Curve.Mix(from.Y, to.Y, share),
                    Curve.Mix(from.U, to.U, share), Curve.Mix(from.V, to.V, share)) { Ink = from.Ink });
            }
            (cut, rest) = (rest, cut);
        }

        private Vertex Place(Vertex vertex, Ink ink)
        {
            Move(vertex.X, vertex.Y, out vertex.X, out vertex.Y);
            vertex.Ink = ink;
            return vertex;
        }

        private int Steps(float radius, float angle)
        {
            var pixels = Math.Max(1f, radius / LocalPixel);
            var step = 2.0 * Math.Acos(1.0 - Math.Min(1.0, Error / pixels));
            return Math.Max(2, (int)Math.Ceiling(Math.Min(angle, Turn) / Math.Min(step, 0.6)));
        }

        private void AddRim(float x, float y, float radius, float from, float to, bool withLast)
        {
            var steps = Steps(radius, to - from);
            for (var i = 0; i < (withLast ? steps + 1 : steps); i++)
            {
                var angle = from + (to - from) * i / steps;
                path.Add(x + (float)Math.Cos(angle) * radius);
                path.Add(y + (float)Math.Sin(angle) * radius);
            }
        }

        private void Fill(Ink ink)
        {
            var count = path.Count / 2;
            var clockwise = 0f;
            for (var i = 0; i < count; i++)
            {
                var next = (i + 1) % count;
                clockwise += path[i * 2] * path[next * 2 + 1] - path[next * 2] * path[i * 2 + 1];
            }
            var side = clockwise >= 0f ? 1f : -1f;
            var half = LocalPixel / 2f;
            var clear = ink.Fade(0f);
            var start = vertices.Count;
            for (var i = 0; i < count; i++)
            {
                Outward(i, count, side, out var nx, out var ny);
                float x = path[i * 2], y = path[i * 2 + 1];
                Add(x - nx * half, y - ny * half, ink);
                Add(x + nx * half, y + ny * half, clear);
            }
            for (var i = 2; i < count; i++) Triangle(start, start + (i - 1) * 2, start + i * 2);
            for (var i = 0; i < count; i++)
            {
                int here = start + i * 2, next = start + (i + 1) % count * 2;
                Triangle(here, here + 1, next);
                Triangle(here + 1, next + 1, next);
            }
        }

        /// <summary>The way out of the polygon at a corner, long enough to move both edges by one.</summary>
        private void Outward(int corner, int count, float side, out float nx, out float ny)
        {
            int before = (corner + count - 1) % count, after = (corner + 1) % count;
            Normal(before, corner, side, out var ax, out var ay);
            Normal(corner, after, side, out var bx, out var by);
            var grow = 1f / Math.Max(0.25f, 1f + ax * bx + ay * by);
            nx = (ax + bx) * grow;
            ny = (ay + by) * grow;
        }

        private void Normal(int from, int to, float side, out float nx, out float ny)
        {
            float dx = path[to * 2] - path[from * 2], dy = path[to * 2 + 1] - path[from * 2 + 1];
            var length = Math.Max(1e-6f, (float)Math.Sqrt(dx * dx + dy * dy));
            nx = dy / length * side;
            ny = -dx / length * side;
        }

        private void Move(float x, float y, out float movedX, out float movedY)
        {
            movedX = frame.X + (x * frame.Cos - y * frame.Sin) * frame.Scale;
            movedY = frame.Y + (x * frame.Sin + y * frame.Cos) * frame.Scale;
        }

        private void Add(float x, float y, Ink ink)
        {
            Move(x, y, out var movedX, out var movedY);
            vertices.Add(new Vertex(movedX, movedY, 0f, 0f) { Ink = ink });
        }

        private void Triangle(int a, int b, int c)
        {
            var last = batches.Count - 1;
            if (last < 0 || batches[last].Material != material)
            {
                batches.Add(new Batch { Material = material, Start = triangles.Count });
                last++;
            }
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
            var batch = batches[last];
            batch.Count += 3;
            batches[last] = batch;
        }
    }
}
