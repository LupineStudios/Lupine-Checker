using Lupinechecker.Menu;
using TMPro;
using UnityEngine;

namespace Lupinechecker
{
    internal sealed class NameTag
    {
        private const float GapBelow = 0.2f;
        private const float RightPadding = 0.012f;
        private const float Spacing = 0.009f;
        private const float IconSize = 0.022f;
        private const float WidthStep = 0.004f;

        private readonly GameObject _root;
        private readonly Card _card;
        private readonly TextMeshPro _name;
        private readonly TextMeshPro _cheater;
        private readonly TextMeshPro _fps;
        private readonly GameObject _icon;
        private readonly MeshRenderer _iconShape;
        private readonly TextMeshPro _mark;
        private int _order = EffectMath.TagOrder(0f);
        private (Color Color, int Background)? _nameColor;
        private Color _readableColor;
        private (string, int, bool, bool, bool, bool)? _layout;
        private bool _outlined;
        private float _width;
        private float _height;

        public NameTag(TMP_FontAsset? font)
        {
            Font = font;
            _root = new GameObject("Lupinechecker Tag");
            _card = new Card(_root.transform, _order);
            _name = CreateLine(Card.TitleSize);
            _cheater = CreateLine(Card.DetailSize);
            _cheater.fontStyle = FontStyles.Bold;
            WorldText.Set(_cheater, "cheater", VerdictStyle.CheaterRed);
            _fps = CreateLine(Card.DetailSize);

            _icon = new GameObject("Warning");
            _icon.transform.SetParent(_root.transform, false);
            _iconShape = Shapes.CreateTriangle(_icon.transform, new Vector3(0f, 0f, -0.001f), IconSize);
            _mark = WorldText.Create(_icon.transform, font, 0.15f, TextAlignmentOptions.Center, _order + 2);
            _mark.rectTransform.sizeDelta = new Vector2(IconSize, IconSize);
            _mark.transform.localPosition = new Vector3(0f, -0.002f, Card.TextDepth);
            _mark.fontStyle = FontStyles.Bold;
            WorldText.Set(_mark, "!", Color.black);
        }

        public TMP_FontAsset? Font { get; }
        public bool IsDestroyed => _root == null;

        public void SetContent(string name, Color nameColor, int fps, Color? warning, bool cheater, TagSettings settings, CardStyle style)
        {
            var colors = (nameColor, style.Background);
            if (_nameColor != colors)
            {
                _nameColor = colors;
                _readableColor = EffectMath.Readable(nameColor, style.Background);
            }

            WorldText.Set(_name, name, style.Title(_readableColor));
            string fpsText = fps > 0 ? $"{fps} FPS" : "";
            WorldText.Set(_fps, fpsText, style.Details);

            bool outlined = !style.HasBackground;
            if (_outlined != outlined)
            {
                _outlined = outlined;
                WorldText.SetOutlined(_name, outlined);
                WorldText.SetOutlined(_cheater, outlined);
                WorldText.SetOutlined(_fps, outlined);
            }

            bool icon = warning != null && settings.ShowIcon.Value;
            var layout = (name, fpsText.Length, cheater, icon, settings.ShowFps.Value, style.HasBar);
            if (_layout != layout)
            {
                _layout = layout;
                Arrange(cheater, icon, settings.ShowFps.Value, Card.LeftPadding(style));
            }

            if (warning != null)
                Shapes.SetColor(_iconShape, warning.Value);
            _card.Draw(style, _width, _height, warning ?? _readableColor);
        }

        public void Place(Vector3 head, float height, Vector3 viewer, float bodyScale, TagSettings settings)
        {
            float distance = Vector3.Distance(head, viewer);
            SetOrder(EffectMath.TagOrder(distance));
            float scale = bodyScale * EffectMath.TagScale(distance, settings.Grow.Value) * settings.Size.Value / 100f;
            Vector3 position = head + Vector3.up * ((height - GapBelow) * bodyScale + _height / 2f * scale);
            Place(position, Quaternion.LookRotation(position - viewer), scale);
        }

        public void Place(Vector3 position, Quaternion rotation, float scale)
        {
            _root.transform.position = position;
            _root.transform.rotation = rotation;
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
            _card.Destroy();
            if (_root != null)
                Object.Destroy(_root);
        }

        private void SetOrder(int order)
        {
            if (_order == order)
                return;

            _order = order;
            _card.SetOrder(order);
            _name.sortingOrder = _cheater.sortingOrder = _fps.sortingOrder = _mark.sortingOrder = order + 2;
        }

        private void Arrange(bool cheater, bool warning, bool showFps, float leftPadding)
        {
            float nameWidth = _name.preferredWidth;
            float cheaterWidth = !cheater ? 0f : _cheater.preferredWidth + (showFps ? Spacing : 0f);
            float fpsWidth = showFps ? _fps.preferredWidth : 0f;
            float content = Mathf.Max(nameWidth, cheaterWidth + fpsWidth);
            float icon = warning ? Spacing + IconSize : 0f;
            _width = Mathf.Ceil((leftPadding + content + icon + RightPadding) / WidthStep) * WidthStep;

            bool twoLines = cheater || showFps;
            _height = twoLines ? Card.Height : Card.SingleLineHeight;
            float left = -_width / 2f + leftPadding;
            SetLine(_name, left, twoLines ? Card.TitleY : 0f, nameWidth);
            SetLine(_cheater, left, Card.DetailY, cheaterWidth);
            SetLine(_fps, left + cheaterWidth, Card.DetailY, fpsWidth);
            _cheater.gameObject.SetActive(cheater);
            _fps.gameObject.SetActive(showFps);
            _icon.SetActive(warning);
            _icon.transform.localPosition = new Vector3(_width / 2f - RightPadding - IconSize / 2f, 0f, 0f);
        }

        private static void SetLine(TextMeshPro line, float left, float y, float width)
        {
            line.rectTransform.sizeDelta = new Vector2(width, Card.Height / 2f);
            line.transform.localPosition = new Vector3(left + width / 2f, y, Card.TextDepth);
        }

        private TextMeshPro CreateLine(float size) => _card.CreateLine(Font, size);
    }
}
