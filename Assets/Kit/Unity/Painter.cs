using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kit
{
    /// <summary>Puts shapes and text on the screen in the order they are drawn. The scene needs no other objects.</summary>
    public sealed class Painter : IDisposable
    {
        private const int Solid = 0;
        private const int LargestText = 420;
        // A new character can move the others inside a font's texture, and then the frame is drawn again.
        private const int Attempts = 4;

        private const MeshUpdateFlags Unchecked =
            MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontResetBoneBounds;

        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
        };

        private readonly Mesh mesh;
        private readonly Shader shader;
        private readonly List<Material> materials = new List<Material>();
        private readonly Dictionary<Font, int> fonts = new Dictionary<Font, int>();
        private bool fontMoved;

        public Shapes Shapes { get; } = new Shapes();
        public View View { get; private set; }

        public Painter(Shader shader)
        {
            this.shader = shader;
            mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            materials.Add(new Material(shader));
            Font.textureRebuilt += OnFontMoved;
        }

        public void Dispose()
        {
            Font.textureRebuilt -= OnFontMoved;
            Drop(mesh);
            foreach (var material in materials) Drop(material);
        }

        private static void Drop(UnityEngine.Object made)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(made);
            else UnityEngine.Object.DestroyImmediate(made);
        }

        /// <summary>Call from OnPostRender. <paramref name="draw"/> can run more than once for one frame.</summary>
        public void Paint(in View view, Action draw)
        {
            View = view;
            for (var attempt = 0; attempt < Attempts; attempt++)
            {
                fontMoved = false;
                Shapes.Clear();
                Shapes.Pixel = 1f / view.Scale;
                draw();
                if (!fontMoved) break;
            }
            Upload();

            GL.PushMatrix();
            GL.LoadPixelMatrix(view.Left, view.Right, view.Bottom, view.Top);
            for (var i = 0; i < Shapes.Batches.Count; i++)
            {
                materials[Shapes.Batches[i].Material].SetPass(0);
                Graphics.DrawMeshNow(mesh, Matrix4x4.identity, i);
            }
            GL.PopMatrix();
        }

        /// <param name="baseline">Height of the line the letters stand on.</param>
        /// <param name="pivot">0 starts the text at x, 0.5 centers it, 1 ends it there.</param>
        public void Text(Font font, string text, float x, float baseline, float size, Ink ink, float pivot = 0.5f)
        {
            var pixels = Request(font, text, size);
            if (pivot != 0f) x -= Measure(font, text, size) * pivot;
            Shapes.Use(MaterialFor(font));
            var unit = size / pixels;
            foreach (var letter in text)
            {
                if (!font.GetCharacterInfo(letter, out var glyph, pixels)) continue;
                float left = x + glyph.minX * unit, right = x + glyph.maxX * unit;
                float top = baseline - glyph.maxY * unit, bottom = baseline - glyph.minY * unit;
                Shapes.Quad(
                    new Vertex(left, top, glyph.uvTopLeft.x, glyph.uvTopLeft.y),
                    new Vertex(right, top, glyph.uvTopRight.x, glyph.uvTopRight.y),
                    new Vertex(right, bottom, glyph.uvBottomRight.x, glyph.uvBottomRight.y),
                    new Vertex(left, bottom, glyph.uvBottomLeft.x, glyph.uvBottomLeft.y),
                    ink);
                x += glyph.advance * unit;
            }
            Shapes.Use(Solid);
        }

        public float Measure(Font font, string text, float size)
        {
            var pixels = Request(font, text, size);
            var width = 0f;
            foreach (var letter in text)
                if (font.GetCharacterInfo(letter, out var glyph, pixels)) width += glyph.advance;
            return width * size / pixels;
        }

        private int Request(Font font, string text, float size)
        {
            var pixels = Mathf.Clamp(Mathf.RoundToInt(size * View.Scale), 8, LargestText);
            font.RequestCharactersInTexture(text, pixels);
            return pixels;
        }

        private int MaterialFor(Font font)
        {
            if (fonts.TryGetValue(font, out var index)) return index;
            index = materials.Count;
            materials.Add(new Material(shader) { mainTexture = font.material.mainTexture });
            fonts.Add(font, index);
            return index;
        }

        private void OnFontMoved(Font font)
        {
            fontMoved = true;
            if (fonts.TryGetValue(font, out var index)) materials[index].mainTexture = font.material.mainTexture;
        }

        private void Upload()
        {
            List<Vertex> vertices = Shapes.Vertices;
            List<int> triangles = Shapes.Triangles;
            mesh.Clear();
            mesh.SetVertexBufferParams(vertices.Count, Layout);
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Count, 0, Unchecked);
            mesh.SetIndexBufferParams(triangles.Count, IndexFormat.UInt32);
            mesh.SetIndexBufferData(triangles, 0, 0, triangles.Count, Unchecked);
            mesh.subMeshCount = Shapes.Batches.Count;
            for (var i = 0; i < Shapes.Batches.Count; i++)
            {
                // Unchecked leaves the vertex range to the caller, and with no range nothing is drawn.
                var part = new SubMeshDescriptor(Shapes.Batches[i].Start, Shapes.Batches[i].Count) { vertexCount = vertices.Count };
                mesh.SetSubMesh(i, part, Unchecked);
            }
        }
    }
}
