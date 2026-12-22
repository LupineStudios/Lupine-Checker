using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Lupinechecker.Menu
{
    internal sealed class MenuCanvas
    {
        private const float TitleSize = 0.24f;
        private const float BodySize = 0.18f;
        private const float BodyPadding = 0.01f;

        private readonly TMP_FontAsset? _gameFont;
        private readonly MeshRenderer _mainPanel;
        private readonly MeshRenderer _sidePanel;
        private readonly MeshRenderer _bodyPanel;
        private readonly TextMeshPro _title;
        private readonly TextMeshPro _sideTitle;
        private readonly TextMeshPro _body;
        private readonly TextMeshPro _heading;
        private readonly TextMeshPro _subheading;
        private readonly MeshRenderer _picture;
        private readonly Material? _pictureMaterial;
        private readonly List<MenuButton> _buttons = new List<MenuButton>();
        private Theme _theme = Theme.All[0];
        private TMP_FontAsset? _font;
        private float _textScale = 1f;
        private int _used;

        public MenuCanvas(Transform root, TMP_FontAsset? gameFont)
        {
            Root = root;
            _gameFont = _font = gameFont;
            _mainPanel = Shapes.CreateQuad(root, new Vector3(0f, 0f, 0.004f), MenuLayout.PanelWidth, MenuLayout.PanelHeight);
            _sidePanel = Shapes.CreateQuad(root, new Vector3(MenuLayout.SidePanelX, 0f, 0.004f),
                MenuLayout.SidePanelWidth, MenuLayout.PanelHeight);
            _bodyPanel = Shapes.CreateQuad(root, Vector3.zero, 1f, 1f);

            Shapes.CreatePicture(root, new Vector3(MenuLayout.LogoX, MenuLayout.TitleY, -0.001f), MenuLayout.LogoSize, "logo.png");

            _title = CreateText(TextAlignmentOptions.Center);
            Place(_title, new ButtonArea(0f, MenuLayout.TitleY, MenuLayout.PanelWidth - MenuLayout.LogoSize * 2f - 0.03f, 0.04f));
            _sideTitle = CreateText(TextAlignmentOptions.Center);
            Place(_sideTitle, new ButtonArea(MenuLayout.SidePanelX, MenuLayout.TitleY, MenuLayout.SidePanelWidth - 0.01f, 0.04f));
            _body = CreateText(TextAlignmentOptions.TopLeft);
            _body.textWrappingMode = TextWrappingModes.Normal;
            _heading = CreateText(TextAlignmentOptions.Center);
            _subheading = CreateText(TextAlignmentOptions.Center);

            _picture = Shapes.CreateQuad(root, Vector3.zero, 1f, 1f);
            Shader pictureShader = Shader.Find("Sprites/Default");
            if (pictureShader != null)
                _pictureMaterial = new Material(pictureShader);
        }

        public Transform Root { get; }

        public void Begin(Theme theme, string font, float textScale, string title)
        {
            _theme = theme;
            _textScale = textScale;
            _font = MenuFonts.Get(font, _gameFont);
            _used = 0;

            Shapes.SetColor(_mainPanel, Shapes.FromHex(theme.Panel));
            Shapes.SetColor(_sidePanel, Shapes.FromHex(theme.Panel));
            WorldText.SetFont(_title, _font, TitleSize * textScale);
            WorldText.SetFont(_sideTitle, _font, BodySize * textScale);
            WorldText.SetFont(_body, _font, BodySize * textScale);

            Color text = Shapes.FromHex(theme.Text);
            WorldText.Set(_title, title, text);
            WorldText.Set(_sideTitle, "Tabs", text);
            _body.gameObject.SetActive(false);
            _bodyPanel.gameObject.SetActive(false);
            _heading.gameObject.SetActive(false);
            _subheading.gameObject.SetActive(false);
            _picture.gameObject.SetActive(false);
        }

        public void Text(ButtonArea area, string text)
        {
            ShowBodyPanel(area);
            Place(_body, new ButtonArea(area.X, area.Y, area.Width - BodyPadding * 2f, area.Height - BodyPadding * 2f));
            WorldText.Set(_body, text, Shapes.FromHex(_theme.Text));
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
                WorldText.Set(line, text, Shapes.FromHex(_theme.Text));
                line.gameObject.SetActive(true);
            }
        }

        public void Picture(ButtonArea area, Texture2D? texture)
        {
            _picture.transform.localPosition = new Vector3(area.X, area.Y, 0f);
            _picture.transform.localScale = new Vector3(area.Width, area.Height, 1f);
            if (texture != null && _pictureMaterial != null)
            {
                _pictureMaterial.mainTexture = texture;
                _picture.sharedMaterial = _pictureMaterial;
            }
            else
            {
                Shapes.SetColor(_picture, Shapes.FromHex(_theme.Button));
            }

            _picture.gameObject.SetActive(true);
        }

        public void Row(ButtonArea area, string left, string right, Color rightColor, Action onPress) =>
            NextButton().Show(area, Shapes.FromHex(_theme.Button), left, Shapes.FromHex(_theme.Text), right, rightColor, onPress);

        public void Button(ButtonArea area, string text, bool active, Action onPress, Theme? colors = null)
        {
            Theme theme = colors ?? _theme;
            Color color = Shapes.FromHex(theme.Text);
            NextButton().Show(area, Shapes.FromHex(active ? theme.Active : theme.Button), text, color, "", color, onPress);
        }

        public void IconButton(ButtonArea area, Icon icon, Action onPress)
        {
            Color color = Shapes.FromHex(_theme.Text);
            NextButton().Show(area, Shapes.FromHex(_theme.Button), "", color, "", color, onPress, icon);
        }

        public void End()
        {
            for (int i = _used; i < _buttons.Count; i++)
                _buttons[i].Hide();
        }

        public bool Press(float x, float y)
        {
            foreach (MenuButton button in _buttons)
            {
                if (button.OnPress == null || !button.Area.Contains(x, y))
                    continue;

                button.OnPress();
                return true;
            }

            return false;
        }

        private void ShowBodyPanel(ButtonArea area)
        {
            _bodyPanel.transform.localPosition = new Vector3(area.X, area.Y, 0f);
            _bodyPanel.transform.localScale = new Vector3(area.Width, area.Height, 1f);
            Shapes.SetColor(_bodyPanel, Shapes.FromHex(_theme.Button));
            _bodyPanel.gameObject.SetActive(true);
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

        private TextMeshPro CreateText(TextAlignmentOptions alignment) => WorldText.Create(Root, _gameFont, BodySize, alignment);
    }
}
