namespace Lupinechecker.Menu
{
    internal readonly struct MenuStyle
    {
        private readonly GradientDirection _direction;
        private readonly float _gradient;
        private readonly float _opacity;
        private readonly float _buttonOpacity;

        public MenuStyle(Theme theme, EffectSettings effects)
        {
            Theme = theme;
            Logo = effects.ThemeLogo.Value ? theme.Logo : Theme.LogoLight;
            PanelRadius = effects.Rounded.Value ? EffectMath.PanelRadius(effects.CornerSize.Value) : 0f;
            ButtonRadius = effects.Rounded.Value && effects.RoundButtons.Value ? EffectMath.ButtonRadius(effects.CornerSize.Value) : 0f;
            _direction = effects.GradientDirection.Value;
            _gradient = effects.Gradient.Value ? EffectMath.GradientAmount(effects.GradientStrength.Value) : 0f;
            _opacity = effects.SeeThrough.Value ? effects.Opacity.Value / 100f : 1f;
            _buttonOpacity = _opacity * (effects.Background.Value ? EffectMath.ButtonOpacityOverBackground : 1f);
        }

        public Theme Theme { get; }
        public int Logo { get; }
        public float PanelRadius { get; }
        public float ButtonRadius { get; }

        public void PaintPanel(Surface surface) =>
            surface.Paint(EffectMath.PanelColors(Theme, _gradient), _direction, _opacity);

        public void PaintButton(Surface surface, Theme colors, bool active) =>
            surface.Paint(EffectMath.ButtonColors(colors, active, _gradient), _direction, _buttonOpacity);
    }
}
