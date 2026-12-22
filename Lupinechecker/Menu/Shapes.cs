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
        private static Mesh? _quad;
        private static Mesh? _triangle;

        public static MeshRenderer CreateQuad(Transform parent, Vector3 position, float width, float height)
        {
            if (_quad == null)
            {
                _quad = CreateMesh(new[] { 0, 3, 1, 3, 0, 2 },
                    new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f));
            }

            return Create(_quad, parent, position, new Vector3(width, height, 1f));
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

        public static void CreatePicture(Transform parent, Vector3 position, float size, string resourceName)
        {
            Shader shader = Shader.Find("Sprites/Default");
            using (Stream? stream = typeof(Shapes).Assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null || shader == null)
                    return;

                var bytes = new MemoryStream();
                stream.CopyTo(bytes);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
                texture.LoadImage(bytes.ToArray());
                CreateQuad(parent, position, size, size).sharedMaterial = new Material(shader) { mainTexture = texture };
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

        private static MeshRenderer Create(Mesh mesh, Transform parent, Vector3 position, Vector3 scale)
        {
            var shape = new GameObject("Shape");
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            shape.AddComponent<MeshFilter>().sharedMesh = mesh;
            return shape.AddComponent<MeshRenderer>();
        }

        private static Mesh CreateMesh(int[] triangles, params Vector3[] vertices)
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
