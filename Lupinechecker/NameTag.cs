using Lupinechecker.Menu;
using TMPro;
using UnityEngine;

namespace Lupinechecker
{
    internal sealed class NameTag
    {
        private const float IconSize = 0.16f;
        private const float LineHeight = 0.115f;
        private const float DarkColorLimit = 0.35f;

        private readonly GameObject _root;
        private readonly TextMeshPro _name;
        private readonly TextMeshPro _cheater;
        private readonly TextMeshPro _fps;
        private readonly GameObject _icon;
        private readonly MeshRenderer _iconShape;
        private Color? _nameColor;

        public NameTag(TMP_FontAsset? font)
        {
            Font = font;
            _root = new GameObject("Lupinechecker Tag");
            _name = CreateLine(font, 1.2f);
            _cheater = CreateLine(font, 1f);
            _cheater.fontStyle = FontStyles.Bold;
            _cheater.transform.localPosition = new Vector3(0f, -LineHeight, 0f);
            WorldText.Set(_cheater, "cheater", VerdictStyle.CheaterRed);
            _fps = CreateLine(font, 0.8f);
            foreach (TextMeshPro line in new[] { _cheater, _fps })
                SetOutline(line, Color.black);

            _icon = new GameObject("Warning");
            _icon.transform.SetParent(_root.transform, false);
            _icon.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            MeshRenderer border = Shapes.CreateTriangle(_icon.transform, new Vector3(0f, 0.004f, 0.002f), IconSize * 1.25f);
            Shapes.SetColor(border, Color.black);
            _iconShape = Shapes.CreateTriangle(_icon.transform, Vector3.zero, IconSize);
            TextMeshPro mark = WorldText.Create(_icon.transform, font, 1.05f, TextAlignmentOptions.Center);
            mark.rectTransform.sizeDelta = new Vector2(IconSize, IconSize);
            mark.transform.localPosition = new Vector3(0f, -0.015f, -0.002f);
            mark.fontStyle = FontStyles.Bold;
            WorldText.Set(mark, "!", Color.black);
        }

        public TMP_FontAsset? Font { get; }
        public bool IsDestroyed => _root == null;

        public void SetContent(string name, Color nameColor, int fps, Color? warning, bool cheater)
        {
            nameColor.a = 1f;
            WorldText.Set(_name, name, nameColor);
            if (_nameColor != nameColor)
            {
                _nameColor = nameColor;
                SetOutline(_name, nameColor.grayscale < DarkColorLimit ? Color.white : Color.black);
            }

            _cheater.gameObject.SetActive(cheater);
            _fps.transform.localPosition = new Vector3(0f, cheater ? -LineHeight * 1.9f : -LineHeight * 0.95f, 0f);
            WorldText.Set(_fps, fps > 0 ? $"{fps} FPS" : "", Color.white);

            _icon.SetActive(warning != null);
            if (warning != null)
                Shapes.SetColor(_iconShape, warning.Value);
        }

        public void Place(Vector3 position, Vector3 viewer, float scale)
        {
            _root.transform.position = position;
            _root.transform.rotation = Quaternion.LookRotation(position - viewer);
            _root.transform.localScale = Vector3.one * scale;
            _root.SetActive(true);
        }

        public void Hide()
        {
            if (_root != null)
                _root.SetActive(false);
        }

        public void Destroy()
        {
            if (_root != null)
                Object.Destroy(_root);
        }

        private static void SetOutline(TextMeshPro text, Color color)
        {
            text.outlineWidth = 0.2f;
            text.outlineColor = color;
        }

        private TextMeshPro CreateLine(TMP_FontAsset? font, float fontSize)
        {
            TextMeshPro text = WorldText.Create(_root.transform, font, fontSize, TextAlignmentOptions.Center);
            text.rectTransform.sizeDelta = new Vector2(3f, 0.2f);
            return text;
        }
    }
}
