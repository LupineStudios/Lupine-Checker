using UnityEngine;

namespace Lupinechecker.Menu
{
    internal sealed class Frame
    {
        private readonly MeshRenderer _renderer;
        private readonly MeshFilter _filter;
        private readonly Mesh _mesh;
        private readonly Material? _material;
        private readonly Color[] _colors;
        private readonly int _rings;
        private (float Width, float Height, float Radius, float Inner, float Middle, float Outer) _shape;
        private (float, float, float)? _opacity;
        private bool _rainbow;

        public Frame(Transform parent, float depth, int order, int rings)
        {
            _rings = rings;
            _renderer = Shapes.CreateQuad(parent, new Vector3(0f, 0f, depth), 1f, 1f, order);
            _filter = _renderer.GetComponent<MeshFilter>();
            _material = Shapes.CreateSpriteMaterial();
            if (_material != null)
                _renderer.sharedMaterial = _material;
            _colors = new Color[rings * EffectMath.OutlinePoints];
            _mesh = Shapes.CreateMesh(Triangles(rings), new Vector3[_colors.Length]);
            _filter.sharedMesh = _mesh;
            Hide();
        }

        public void SetOrder(int order) => _renderer.sortingOrder = order;

        public void Hide() => _renderer.gameObject.SetActive(false);

        public void Destroy()
        {
            Object.Destroy(_mesh);
            if (_material != null)
                Object.Destroy(_material);
        }

        public void ShowLine(ButtonArea area, float radius, float width, Color color, BorderColor mode, float time) =>
            Show(area, radius, -width, 0f, 0f, (1f, 1f, 1f), color, mode, time);

        public void ShowGlow(ButtonArea area, float radius, float size, float opacity, Color color, BorderColor mode, float time) =>
            Show(area, radius, 0f, size * 0.35f, size, (opacity, opacity * 0.4f, 0f), color, mode, time);

        private void Show(ButtonArea area, float radius, float inner, float middle, float outer, (float, float, float) opacity,
            Color color, BorderColor mode, float time)
        {
            if (_material == null)
                return;

            var shape = (area.Width, area.Height, radius, inner, middle, outer);
            if (_shape != shape)
            {
                _shape = shape;
                var vertices = new Vector3[_colors.Length];
                for (int ring = 0; ring < _rings; ring++)
                {
                    float offset = ring == 0 ? inner : ring == 1 ? middle : outer;
                    Vector2[] outline = EffectMath.Outline(area.Width + offset * 2f, area.Height + offset * 2f, Mathf.Max(0f, radius + offset));
                    for (int i = 0; i < outline.Length; i++)
                        vertices[ring * outline.Length + i] = outline[i];
                }

                _mesh.vertices = vertices;
                _mesh.RecalculateBounds();
            }

            bool rainbow = mode == BorderColor.Rainbow;
            if (rainbow || _rainbow || _opacity != opacity)
            {
                _rainbow = rainbow;
                _opacity = opacity;
                PaintVertices(rainbow, opacity, time);
            }

            color = rainbow ? Color.white : color;
            color.a = mode == BorderColor.Pulse ? 0.55f + 0.45f * Mathf.Sin(time * 2.5f) : 1f;
            _material.color = color;

            Vector3 position = _renderer.transform.localPosition;
            _renderer.transform.localPosition = new Vector3(area.X, area.Y, position.z);
            _renderer.gameObject.SetActive(true);
        }

        private void PaintVertices(bool rainbow, (float Inner, float Middle, float Outer) opacity, float time)
        {
            for (int i = 0; i < EffectMath.OutlinePoints; i++)
            {
                Color color = rainbow
                    ? Shapes.ToVertexColor(Color.HSVToRGB(Mathf.Repeat(i / (float)EffectMath.OutlinePoints + time * 0.1f, 1f), 0.7f, 1f))
                    : Color.white;
                for (int ring = 0; ring < _rings; ring++)
                {
                    color.a = ring == 0 ? opacity.Inner : ring == 1 ? opacity.Middle : opacity.Outer;
                    _colors[ring * EffectMath.OutlinePoints + i] = color;
                }
            }

            _mesh.colors = _colors;
        }

        private static int[] Triangles(int rings)
        {
            const int points = EffectMath.OutlinePoints;
            var triangles = new int[(rings - 1) * points * 6];
            int next = 0;
            for (int ring = 0; ring < rings - 1; ring++)
            {
                for (int i = 0; i < points; i++)
                {
                    int inner = ring * points + i;
                    int innerNext = ring * points + (i + 1) % points;
                    int outer = inner + points;
                    int outerNext = innerNext + points;
                    foreach (int corner in new[] { inner, innerNext, outer, outer, innerNext, outerNext })
                        triangles[next++] = corner;
                }
            }

            return triangles;
        }
    }
}
