using UnityEngine;

namespace Lupinechecker.Menu
{
    internal readonly struct CardStyle
    {
        private readonly Theme _theme;
        private readonly GradientDirection _direction;
        private readonly CardColor _bar;
        private readonly CardColor _border;
        private readonly bool _themeTitle;
        private readonly bool _themeDetails;
        private readonly float _gradient;
        private readonly float _opacity;

        public CardStyle(Theme theme, EffectSettings effects, CardSettings card)
        {
            _theme = theme;
            _direction = effects.GradientDirection.Value;
            _bar = card.Bar.Value;
            _border = card.Border.Value;
            _themeTitle = card.ThemeTitle.Value;
            _themeDetails = card.ThemeDetails.Value;
            HasBackground = card.Background.Value;

            Radius = card.Corners.Value == CardCorners.Menu
                ? effects.Rounded.Value ? EffectMath.PanelRadius(effects.CornerSize.Value) : 0f
                : EffectMath.CardRadius(card.Corners.Value);

            bool blend = card.Gradient.Value == CardGradient.Menu ? effects.Gradient.Value : card.Gradient.Value == CardGradient.On;
            _gradient = blend ? EffectMath.GradientAmount(effects.GradientStrength.Value) : 0f;

            int opacity = card.Opacity.Value > 0 ? card.Opacity.Value : effects.SeeThrough.Value ? effects.Opacity.Value : 100;
            _opacity = opacity / 100f;
        }

        public float Radius { get; }
        public bool HasBackground { get; }
        public bool HasBar => _bar != CardColor.Off;
        public bool HasBorder => _border != CardColor.Off;
        public bool IsSolid => _opacity >= 1f;
        public int Background => _theme.Button;
        public Color Accent => EffectMath.Readable(Shapes.FromHex(_theme.Accent), _theme.Button);

        public Color Title(Color own) => _themeTitle ? Accent : own;
        public Color Details => _themeDetails ? Accent : Shapes.FromHex(_theme.Text);
        public Color BarColor(Color status) => _bar == CardColor.Theme ? Accent : status;
        public Color BorderColor(Color status) => _border == CardColor.Theme ? Accent : status;

        public void Paint(Surface surface) =>
            surface.Paint(EffectMath.ButtonColors(_theme, false, _gradient), _direction, _opacity);

        public void PaintBacking(Surface surface)
        {
            int color = EffectMath.ButtonColors(_theme, false, _gradient).End;
            surface.Paint((color, color), _direction, 1f);
        }
    }
}
