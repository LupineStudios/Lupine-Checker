using TMPro;
using UnityEngine;

namespace Lupinechecker.Menu
{
    internal sealed class Card
    {
        public const float Height = 0.055f;
        public const float SingleLineHeight = 0.036f;
        public const float TitleSize = 0.2f;
        public const float DetailSize = 0.15f;
        public const float TitleY = 0.012f;
        public const float DetailY = -0.013f;
        public const float TextDepth = -0.002f;

        private const float BarWidth = 0.006f;
        private const float BorderWidth = 0.0012f;
        private const float PaddingWithBar = 0.02f;
        private const float PaddingWithoutBar = 0.013f;

        private readonly Transform _parent;
        private readonly Surface _backing;
        private readonly Surface _background;
        private readonly MeshRenderer _bar;
        private readonly Frame _border;
        private int _order;

        public Card(Transform parent, int order)
        {
            _parent = parent;
            _order = order;
            _backing = new Surface(parent, order);
            _background = new Surface(parent, order);
            _bar = Shapes.CreateQuad(parent, Vector3.zero, BarWidth, Height, order + 1);
            _border = new Frame(parent, -0.0005f, order + 1, 2);
        }

        public static float LeftPadding(CardStyle style) => style.HasBar ? PaddingWithBar : PaddingWithoutBar;

        public void Draw(CardStyle style, float width, float height, Color status)
        {
            var area = new ButtonArea(0f, 0f, width, height);
            if (style.HasBackground)
            {
                _background.Place(area, 0f, style.Radius);
                style.Paint(_background);
            }
            else
            {
                _background.Hide();
            }

            if (style.HasBackground && style.IsSolid)
            {
                _backing.Place(area, 0.001f, style.Radius);
                style.PaintBacking(_backing);
            }
            else
            {
                _backing.Hide();
            }

            _bar.gameObject.SetActive(style.HasBar);
            if (style.HasBar)
            {
                float inset = style.Radius > 0f ? BarWidth : 0f;
                _bar.transform.localPosition = new Vector3((BarWidth - width) / 2f + inset, 0f, -0.001f);
                _bar.transform.localScale = new Vector3(BarWidth, height - Mathf.Min(style.Radius, height / 3f) * 1.5f, 1f);
                Shapes.SetColor(_bar, ToColorStep(style.BarColor(status)));
            }

            if (style.HasBorder)
                _border.ShowLine(area, Mathf.Min(style.Radius, height / 2f), BorderWidth, style.BorderColor(status), BorderColor.Theme, 0f);
            else
                _border.Hide();
        }

        public void SetOrder(int order)
        {
            _order = order;
            _backing.SetOrder(order);
            _background.SetOrder(order);
            _bar.sortingOrder = order + 1;
            _border.SetOrder(order + 1);
        }

        public void Destroy() => _border.Destroy();

        public TextMeshPro CreateLine(TMP_FontAsset? font, float size) =>
            WorldText.Create(_parent, font, size, TextAlignmentOptions.Left, _order + 2);

        private static Color ToColorStep(Color color) =>
            new Color(Mathf.Round(color.r * 15f) / 15f, Mathf.Round(color.g * 15f) / 15f, Mathf.Round(color.b * 15f) / 15f);
    }
}
