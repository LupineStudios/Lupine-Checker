using System;
using UnityEngine;

namespace Lupinechecker.Menu
{
    internal sealed class Backdrop
    {
        private const float Opacity = 0.6f;

        private readonly ButtonArea _area;
        private readonly MeshRenderer _renderer;
        private readonly Mesh _mesh;
        private readonly Material? _material;
        private Vector3[] _vertices = Array.Empty<Vector3>();
        private Color[] _colors = Array.Empty<Color>();

        public Backdrop(Transform parent, ButtonArea area, float depth, int order)
        {
            _area = area;
            _renderer = Shapes.CreateQuad(parent, new Vector3(area.X, area.Y, depth), 1f, 1f, order);
            _mesh = new Mesh();
            _mesh.MarkDynamic();
            _renderer.GetComponent<MeshFilter>().sharedMesh = _mesh;
            _material = Shapes.CreateSpriteMaterial();
            if (_material != null)
                _renderer.sharedMaterial = _material;
            Hide();
        }

        public void Hide() => _renderer.gameObject.SetActive(false);

        public void Show(BackgroundStyle style, EffectAmount amount, float radius, Color color, float time)
        {
            if (_material == null)
                return;

            int count = EffectMath.ParticleCount(amount, _area.Width, _area.Height);
            bool resized = _vertices.Length != count * 4;
            if (resized)
                Resize(count);

            for (int i = 0; i < count; i++)
            {
                Particle particle = EffectMath.GetParticle(style, i, count, time, _area.Width, _area.Height, radius);
                float half = particle.Size / 2f;
                for (int corner = 0; corner < 4; corner++)
                {
                    float x = corner % 2 == 0 ? -half : half;
                    float y = corner < 2 ? -half : half;
                    _vertices[i * 4 + corner] = new Vector3(particle.X + x, particle.Y + y);
                    _colors[i * 4 + corner] = new Color(1f, 1f, 1f, particle.Alpha);
                }
            }

            _mesh.vertices = _vertices;
            _mesh.colors = _colors;
            if (resized)
                _mesh.triangles = Triangles(count);
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(_area.Width, _area.Height, 0.01f));

            color.a = Opacity;
            _material.color = color;
            _material.mainTexture = Shapes.GetDot(style == BackgroundStyle.Bubbles);
            _renderer.gameObject.SetActive(true);
        }

        private void Resize(int count)
        {
            _mesh.Clear();
            _vertices = new Vector3[count * 4];
            _colors = new Color[count * 4];
            var uv = new Vector2[count * 4];
            for (int i = 0; i < uv.Length; i++)
                uv[i] = new Vector2(i % 2, i % 4 / 2);
            _mesh.vertices = _vertices;
            _mesh.uv = uv;
        }

        private static int[] Triangles(int count)
        {
            var triangles = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                int first = i * 4;
                int next = i * 6;
                triangles[next] = first;
                triangles[next + 1] = first + 3;
                triangles[next + 2] = first + 1;
                triangles[next + 3] = first + 3;
                triangles[next + 4] = first;
                triangles[next + 5] = first + 2;
            }

            return triangles;
        }
    }
}
