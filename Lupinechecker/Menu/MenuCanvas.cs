using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Lupinechecker.Menu
{
    internal sealed class MenuCanvas
    {
        public const int ButtonOrder = 4;
        public const int IconOrder = 6;
        public const int TextOrder = 7;

        private const int PanelOrder = 1;
        private const int BackdropOrder = 2;
        private const int BorderOrder = 3;
        private const int TouchOrder = 5;
        private const float PanelDepth = 0.004f;
        private const float TouchLineWidth = 0.0025f;
        private const float TouchDistance = 0.1f;
        private const float TitleSize = 0.24f;
        private const float BodySize = 0.18f;
        private const float BodyPadding = 0.01f;

        private readonly TMP_FontAsset? _gameFont;
        private readonly Panel _mainPanel;
        private readonly Panel _sidePanel;
        private readonly Surface _bodyPanel;
        private readonly Frame _touch;
        private readonly TextMeshPro _title;
        private readonly TextMeshPro _sideTitle;
        private readonly TextMeshPro _body;
        private readonly TextMeshPro _heading;
        private readonly TextMeshPro _subheading;
        private readonly Surface _picture;
        private readonly Material? _pictureMaterial;
        private readonly Material? _logo;
        private readonly List<MenuButton> _buttons = new List<MenuButton>();
        private MenuStyle _style;
        private TMP_FontAsset? _font;
        private float _textScale = 1f;
        private int _used;
        private float _effectTime;
        private float _pressedFor = float.MaxValue;
        private ButtonArea _pressed;

        public MenuCanvas(Transform root, TMP_FontAsset? gameFont)
        {
            Root = root;
            _gameFont = _font = gameFont;
            _mainPanel = new Panel(root, MenuLayout.MainPanel);
            _sidePanel = new Panel(root, MenuLayout.SidePanel);
            _bodyPanel = new Surface(root, ButtonOrder);
            _touch = new Frame(root, -0.001f, TouchOrder, 2);

            _logo = Shapes.CreateSilhouette(root, new Vector3(MenuLayout.LogoX, MenuLayout.TitleY, -0.001f), MenuLayout.LogoSize, "logo.png", IconOrder);

            _title = CreateText(TextAlignmentOptions.Center);
            Place(_title, new ButtonArea(0f, MenuLayout.TitleY, MenuLayout.PanelWidth - MenuLayout.LogoSize * 2f - 0.03f, 0.04f));
            _sideTitle = CreateText(TextAlignmentOptions.Center);
            Place(_sideTitle, new ButtonArea(MenuLayout.SidePanelX, MenuLayout.TitleY, MenuLayout.SidePanelWidth - 0.01f, 0.04f));
            _body = CreateText(TextAlignmentOptions.TopLeft);
            _body.textWrappingMode = TextWrappingModes.Normal;
            _heading = CreateText(TextAlignmentOptions.Center);
            _subheading = CreateText(TextAlignmentOptions.Center);

            _picture = new Surface(root, ButtonOrder);
            _pictureMaterial = Shapes.CreateSpriteMaterial();
        }

        public Transform Root { get; }

        public void Begin(MenuStyle style, string font, float textScale, string title)
        {
            _style = style;
            _textScale = textScale;
            _font = MenuFonts.Get(font, _gameFont);
            _used = 0;

            _mainPanel.Draw(style);
            _sidePanel.Draw(style);
            if (_logo != null)
                _logo.color = Shapes.FromHex(style.Logo);
            WorldText.SetFont(_title, _font, TitleSize * textScale);
            WorldText.SetFont(_sideTitle, _font, BodySize * textScale);
            WorldText.SetFont(_body, _font, BodySize * textScale);

            Color text = Shapes.FromHex(style.Theme.Text);
            WorldText.Set(_title, title, text);
            WorldText.Set(_sideTitle, "Tabs", text);
            _body.gameObject.SetActive(false);
            _bodyPanel.Hide();
            _heading.gameObject.SetActive(false);
            _subheading.gameObject.SetActive(false);
            _picture.Hide();
        }

        public void Text(ButtonArea area, string text)
        {
            ShowBodyPanel(area);
            Place(_body, new ButtonArea(area.X, area.Y, area.Width - BodyPadding * 2f, area.Height - BodyPadding * 2f));
            WorldText.Set(_body, text, Shapes.FromHex(_style.Theme.Text));
            _body.gameObject.SetActive(true);
        }

        public void Heading(ButtonArea panel, ButtonArea first, string firstText, ButtonArea second, string secondText)
        {
            ShowBodyPanel(panel);
            Line(_heading, first, firstText, TitleSize);
            Line(_subheading, second, secondText, BodySize);

            void Line(TextMeshPro line, ButtonArea area, string text, float size)
            {
                WorldText.SetFont(line, _font, size * _textScale);
                Place(line, area);
                WorldText.Set(line, text, Shapes.FromHex(_style.Theme.Text));
                line.gameObject.SetActive(true);
            }
        }

        public void Picture(ButtonArea area, Texture2D? texture)
        {
            _picture.Place(area, 0f, _style.ButtonRadius);
            if (texture != null && _pictureMaterial != null)
            {
                _pictureMaterial.mainTexture = texture;
                _picture.SetMaterial(_pictureMaterial);
            }
            else
            {
                _style.PaintButton(_picture, _style.Theme, false);
            }
        }

        public void Row(ButtonArea area, string left, string right, Color rightColor, Action onPress) =>
            NextButton().Show(area, _style, _style.Theme, false, left, right, rightColor, onPress);

        public void Button(ButtonArea area, string text, bool active, Action onPress, Theme? colors = null) =>
            NextButton().Show(area, _style, colors ?? _style.Theme, active, text, "", Color.white, onPress);

        public void IconButton(ButtonArea area, Icon icon, Action onPress) =>
            NextButton().Show(area, _style, _style.Theme, false, "", "", Color.white, onPress, icon);

        public void End()
        {
            for (int i = _used; i < _buttons.Count; i++)
                _buttons[i].Hide();
        }

        public void Animate(EffectSettings effects, float elapsed, Vector3? finger)
        {
            _effectTime += elapsed * EffectMath.SpeedFactor(effects.Speed.Value);
            _mainPanel.Animate(effects, _style, _effectTime);
            _sidePanel.Animate(effects, _style, _effectTime);

            if (_pressedFor < 1f)
                _pressedFor += elapsed;
            float pop = effects.Animations.Value ? EffectMath.Pop(_pressedFor, EffectMath.OpenSeconds(effects.AnimationSpeed.Value)) : 1f;

            MenuButton? touched = null;
            for (int i = 0; i < _used; i++)
            {
                MenuButton button = _buttons[i];
                bool pressed = button.Area.X == _pressed.X && button.Area.Y == _pressed.Y;
                button.SetScale(pressed ? pop : 1f);
                if (effects.TouchHighlight.Value && finger is { } tip && Mathf.Abs(tip.z) < TouchDistance && button.Area.Contains(tip.x, tip.y))
                    touched = button;
            }

            if (touched != null)
                _touch.ShowLine(touched.Area, _style.ButtonRadius, TouchLineWidth, Shapes.FromHex(_style.Theme.Accent), BorderColor.Theme, _effectTime);
            else
                _touch.Hide();
        }

        public bool Press(float x, float y)
        {
            foreach (MenuButton button in _buttons)
            {
                if (button.OnPress == null || !button.Area.Contains(x, y))
                    continue;

                _pressed = button.Area;
                _pressedFor = 0f;
                button.OnPress();
                return true;
            }

            return false;
        }

        private void ShowBodyPanel(ButtonArea area)
        {
            _bodyPanel.Place(area, 0f, _style.ButtonRadius);
            _style.PaintButton(_bodyPanel, _style.Theme, false);
        }

        private static void Place(TextMeshPro text, ButtonArea area)
        {
            text.rectTransform.sizeDelta = new Vector2(area.Width, area.Height);
            text.transform.localPosition = new Vector3(area.X, area.Y, -0.002f);
        }

        private MenuButton NextButton()
        {
            if (_used == _buttons.Count)
                _buttons.Add(new MenuButton(Root));
            MenuButton button = _buttons[_used++];
            button.SetFont(_font, _textScale);
            return button;
        }

        private TextMeshPro CreateText(TextAlignmentOptions alignment) => WorldText.Create(Root, _gameFont, BodySize, alignment, TextOrder);

        private sealed class Panel
        {
            private readonly ButtonArea _area;
            private readonly Surface _surface;
            private readonly Backdrop _backdrop;
            private readonly Frame _border;
            private readonly Frame _glow;

            public Panel(Transform root, ButtonArea area)
            {
                _area = area;
                _surface = new Surface(root, PanelOrder);
                _backdrop = new Backdrop(root, area, 0.003f, BackdropOrder);
                _border = new Frame(root, 0.002f, BorderOrder, 2);
                _glow = new Frame(root, 0.005f, 0, 3);
            }

            public void Draw(MenuStyle style)
            {
                _surface.Place(_area, PanelDepth, style.PanelRadius);
                style.PaintPanel(_surface);
            }

            public void Animate(EffectSettings effects, MenuStyle style, float time)
            {
                Color accent = Shapes.FromHex(style.Theme.Accent);
                if (effects.Background.Value)
                    _backdrop.Show(effects.BackgroundStyle.Value, effects.BackgroundAmount.Value, style.PanelRadius, accent, time);
                else
                    _backdrop.Hide();

                if (effects.Border.Value)
                    _border.ShowLine(_area, style.PanelRadius, EffectMath.BorderWidth(effects.BorderWidth.Value), accent, effects.BorderColor.Value, time);
                else
                    _border.Hide();

                if (effects.Glow.Value)
                    _glow.ShowGlow(_area, style.PanelRadius, EffectMath.GlowSize(effects.GlowSize.Value),
                        EffectMath.GlowOpacity(effects.GlowStrength.Value), accent, effects.BorderColor.Value, time);
                else
                    _glow.Hide();
            }
        }
    }
}
