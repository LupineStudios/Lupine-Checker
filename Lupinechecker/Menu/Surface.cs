using UnityEngine;

namespace Lupinechecker.Menu
{
    internal sealed class Surface
    {
        private readonly MeshFilter _filter;
        private readonly MeshRenderer _renderer;

        public Surface(Transform parent, int order)
        {
            _renderer = Shapes.CreateQuad(parent, Vector3.zero, 1f, 1f, order);
            _filter = _renderer.GetComponent<MeshFilter>();
        }

        public void Place(ButtonArea area, float depth, float radius)
        {
            _filter.sharedMesh = Shapes.GetRounded(area.Width, area.Height, radius);
            _renderer.transform.localPosition = new Vector3(area.X, area.Y, depth);
            _renderer.gameObject.SetActive(true);
        }

        public void Paint((int Start, int End) colors, GradientDirection direction, float opacity)
        {
            Material? material = colors.Start == colors.End && opacity >= 1f
                ? null
                : Shapes.GetGradient(colors.Start, colors.End, direction, opacity);
            if (material == null)
                Shapes.SetColor(_renderer, Shapes.FromHex(colors.Start));
            else
                SetMaterial(material);
        }

        public void SetMaterial(Material material)
        {
            if (_renderer.sharedMaterial != material)
                _renderer.sharedMaterial = material;
        }

        public void SetOrder(int order) => _renderer.sortingOrder = order;

        public void Hide() => _renderer.gameObject.SetActive(false);
    }
}
