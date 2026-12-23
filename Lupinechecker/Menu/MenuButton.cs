using System;
using TMPro;
using UnityEngine;

namespace Lupinechecker.Menu
{
    internal sealed class MenuButton
    {
        private const float Padding = 0.008f;
        private const float FontSize = 0.18f;
        private const float IconScale = 0.55f;

        private readonly GameObject _root;
        private readonly Surface _background;
        private readonly TextMeshPro _left;
        private readonly TextMeshPro _right;
        private readonly MeshRenderer _icon;
        private readonly MeshFilter _iconMesh;

        public MenuButton(Transform menu)
        {
            _root = new GameObject("Button");
            _root.transform.SetParent(menu, false);
            _background = new Surface(_root.transform, MenuCanvas.ButtonOrder);
            _left = WorldText.Create(_root.transform, null, FontSize, TextAlignmentOptions.Left, MenuCanvas.TextOrder);
            _right = WorldText.Create(_root.transform, null, FontSize, TextAlignmentOptions.Right, MenuCanvas.TextOrder);
            _icon = Shapes.CreateQuad(_root.transform, new Vector3(0f, 0f, -0.002f), 1f, 1f, MenuCanvas.IconOrder);
            _iconMesh = _icon.GetComponent<MeshFilter>();
        }

        public ButtonArea Area { get; private set; }
        public Action? OnPress { get; private set; }

        public void SetFont(TMP_FontAsset? font, float textScale)
        {
            WorldText.SetFont(_left, font, FontSize * textScale);
            WorldText.SetFont(_right, font, FontSize * textScale);
        }

        public void Show(ButtonArea area, MenuStyle style, Theme colors, bool active, string left, string right, Color rightColor, Action onPress, Icon icon = Icon.None)
        {
            Area = area;
            OnPress = onPress;
            _root.transform.localPosition = new Vector3(area.X, area.Y, 0f);
            _background.Place(new ButtonArea(0f, 0f, area.Width, area.Height), 0f, style.ButtonRadius);
            style.PaintButton(_background, colors, active);
            Color leftColor = Shapes.FromHex(colors.Text);

            bool split = right.Length > 0;
            float width = area.Width - Padding * 2f;
            float half = split ? width / 2f : width;
            _left.rectTransform.sizeDelta = _right.rectTransform.sizeDelta = new Vector2(half, area.Height);
            _left.transform.localPosition = new Vector3(split ? -width / 4f : 0f, 0f, -0.002f);
            _right.transform.localPosition = new Vector3(width / 4f, 0f, -0.002f);
            _left.alignment = split ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
            WorldText.Set(_left, left, leftColor);
            WorldText.Set(_right, right, rightColor);

            _icon.gameObject.SetActive(icon != Icon.None);
            if (icon != Icon.None)
            {
                float size = Mathf.Min(area.Width, area.Height) * IconScale;
                _icon.transform.localScale = new Vector3(size, size, 1f);
                _iconMesh.sharedMesh = Shapes.GetIcon(icon);
                Shapes.SetColor(_icon, leftColor);
            }

            _root.SetActive(true);
        }

        public void SetScale(float scale)
        {
            if (_root.transform.localScale.x != scale)
                _root.transform.localScale = new Vector3(scale, scale, 1f);
        }

        public void Hide()
        {
            OnPress = null;
            _root.SetActive(false);
        }
    }
}
