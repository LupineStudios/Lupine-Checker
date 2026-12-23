using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Lupinechecker.Menu
{
    internal static class Shapes
    {
        private static readonly string[] ShaderNames =
        {
            "GorillaTag/UberShader", "Universal Render Pipeline/Unlit", "Sprites/Default", "GUI/Text Shader"
        };

        private static readonly string[] ColorProperties = { "_BaseColor", "_Color" };

        private static readonly Dictionary<Color, Material> Materials = new Dictionary<Color, Material>();
        private static readonly Dictionary<Icon, Mesh> IconMeshes = new Dictionary<Icon, Mesh>();
        private static readonly Dictionary<(int, int, GradientDirection, float), Material> Gradients =
            new Dictionary<(int, int, GradientDirection, float), Material>();
        private static readonly Dictionary<(float, float, float), Mesh> RoundedMeshes = new Dictionary<(float, float, float), Mesh>();
        private static readonly Texture2D?[] Dots = new Texture2D?[2];
        private const int GradientPixels = 32;
        private const int DotPixels = 32;
        private static Mesh? _quad;
        private static Mesh? _triangle;

        public static MeshRenderer CreateQuad(Transform parent, Vector3 position, float width, float height, int order = 0)
        {
            if (_quad == null)
            {
                _quad = CreateMesh(new[] { 0, 3, 1, 3, 0, 2 },
                    new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f));
            }

            MeshRenderer quad = Create(_quad, parent, position, new Vector3(width, height, 1f));
            quad.sortingOrder = order;
            return quad;
        }

        public static MeshRenderer CreateTriangle(Transform parent, Vector3 position, float size)
        {
            if (_triangle == null)
            {
                _triangle = CreateMesh(new[] { 0, 1, 2 },
                    new Vector3(-0.5f, -0.43f), new Vector3(0f, 0.43f), new Vector3(0.5f, -0.43f));
            }

            return Create(_triangle, parent, position, new Vector3(size, size, 1f));
        }

        public static void SetColor(MeshRenderer shape, Color color)
        {
            Material material = GetMaterial(color);
            if (shape.sharedMaterial != material)
                shape.sharedMaterial = material;
        }

        public static Material? CreateSilhouette(Transform parent, Vector3 position, float size, string resourceName, int order)
        {
            Material? material = CreateSpriteMaterial();
            using (Stream? stream = typeof(Shapes).Assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null || material == null)
                    return null;

                var bytes = new MemoryStream();
                stream.CopyTo(bytes);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
                texture.LoadImage(bytes.ToArray());
                Color32[] pixels = texture.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color32(255, 255, 255, pixels[i].a);
                texture.SetPixels32(pixels);
                texture.Apply(true);
                material.mainTexture = texture;
                CreateQuad(parent, position, size, size, order).sharedMaterial = material;
                return material;
            }
        }

        public static Mesh GetIcon(Icon icon)
        {
            if (IconMeshes.TryGetValue(icon, out Mesh? mesh) && mesh != null)
                return mesh;

            List<(float X, float Y)> points = Icons.GetTriangles(icon);
            var vertices = new Vector3[points.Count];
            var triangles = new int[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                vertices[i] = new Vector3(points[i].X, points[i].Y);
                triangles[i] = i;
            }

            return IconMeshes[icon] = CreateMesh(triangles, vertices);
        }

        public static Color FromHex(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);

        public static Color ToVertexColor(Color color) =>
            QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;

        public static Material? CreateSpriteMaterial()
        {
            Shader shader = Shader.Find("Sprites/Default");
            return shader != null ? new Material(shader) : null;
        }

        public static Material? GetGradient(int start, int end, GradientDirection direction, float opacity)
        {
            if (Gradients.TryGetValue((start, end, direction, opacity), out Material? material) && material != null)
                return material;

            material = CreateSpriteMaterial();
            if (material == null)
                return null;

            material.mainTexture = CreateTexture(GradientPixels, (x, y) =>
                Color.Lerp(FromHex(start), FromHex(end), EffectMath.GradientPosition(direction, x, y)));
            material.color = new Color(1f, 1f, 1f, opacity);
            Gradients[(start, end, direction, opacity)] = material;
            return material;
        }

        public static Mesh GetRounded(float width, float height, float radius)
        {
            if (RoundedMeshes.TryGetValue((width, height, radius), out Mesh? mesh) && mesh != null)
                return mesh;

            Vector2[] outline = EffectMath.Outline(width, height, radius);
            var vertices = new Vector3[outline.Length + 1];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[outline.Length * 3];
            uv[outline.Length] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < outline.Length; i++)
            {
                vertices[i] = outline[i];
                uv[i] = new Vector2(outline[i].x / width + 0.5f, outline[i].y / height + 0.5f);
                triangles[i * 3] = outline.Length;
                triangles[i * 3 + 1] = (i + 1) % outline.Length;
                triangles[i * 3 + 2] = i;
            }

            mesh = CreateMesh(triangles, vertices);
            mesh.uv = uv;
            return RoundedMeshes[(width, height, radius)] = mesh;
        }

        public static Texture2D GetDot(bool hollow)
        {
            Texture2D? dot = Dots[hollow ? 1 : 0];
            if (dot == null)
            {
                Dots[hollow ? 1 : 0] = dot = CreateTexture(DotPixels, (x, y) =>
                    new Color(1f, 1f, 1f, EffectMath.DotOpacity(x, y, hollow)));
            }

            return dot;
        }

        private static Texture2D CreateTexture(int size, Func<float, float, Color> pixel)
        {
            var pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = pixel(i % size / (size - 1f), i / size / (size - 1f));

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private static MeshRenderer Create(Mesh mesh, Transform parent, Vector3 position, Vector3 scale)
        {
            var shape = new GameObject("Shape");
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            shape.AddComponent<MeshFilter>().sharedMesh = mesh;
            return shape.AddComponent<MeshRenderer>();
        }

        public static Mesh CreateMesh(int[] triangles, params Vector3[] vertices)
        {
            var normals = new Vector3[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var colors = new Color[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                normals[i] = Vector3.back;
                uv[i] = new Vector2(vertices[i].x + 0.5f, vertices[i].y + 0.5f);
                colors[i] = Color.white;
            }

            return new Mesh { vertices = vertices, triangles = triangles, normals = normals, uv = uv, colors = colors };
        }

        public static Material GetMaterial(Color color)
        {
            if (Materials.TryGetValue(color, out Material? material) && material != null)
                return material;

            Shader? shader = null;
            foreach (string name in ShaderNames)
            {
                shader = Shader.Find(name);
                if (shader != null)
                    break;
            }

            material = new Material(shader);
            Tint(material, color);
            Materials[color] = material;
            return material;
        }

        public static void Tint(Material material, Color color)
        {
            foreach (string property in ColorProperties)
            {
                if (material.HasProperty(property))
                    material.SetColor(property, color);
            }
        }
    }
}
