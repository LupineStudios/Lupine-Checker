using System;
using BepInEx.Configuration;
using Lupinechecker.Menu;

namespace Lupinechecker
{
    internal sealed class EffectSettings
    {
        private const string Section = "Effects";

        private static readonly int[] Opacities = { 50, 60, 70, 80, 90 };

        private readonly ConfigEntry<bool>[] _switches;

        public EffectSettings(ConfigFile config)
        {
            Rounded = config.Bind(Section, "RoundedCorners", true, "Round the corners of the menu and notifications.");
            CornerSize = config.Bind(Section, "CornerSize", EffectSize.Medium, "How round the corners are.");
            RoundButtons = config.Bind(Section, "RoundButtons", true, "Also round the buttons.");
            Gradient = config.Bind(Section, "Gradient", true, "Blend the menu colors.");
            GradientDirection = config.Bind(Section, "GradientDirection", Menu.GradientDirection.Down, "Direction of the blend.");
            GradientStrength = config.Bind(Section, "GradientStrength", EffectStrength.Normal, "How strong the blend is.");
            Background = config.Bind(Section, "Background", true, "Moving background behind the buttons.");
            BackgroundStyle = config.Bind(Section, "BackgroundStyle", Menu.BackgroundStyle.Snow, "What moves in the background.");
            BackgroundAmount = config.Bind(Section, "BackgroundAmount", EffectAmount.Normal, "How much moves in the background.");
            Border = config.Bind(Section, "Border", true, "Line around the menu.");
            BorderWidth = config.Bind(Section, "BorderWidth", EffectSize.Small, "Width of the line.");
            BorderColor = config.Bind(Section, "BorderColor", Menu.BorderColor.Theme, "Color of the line and the glow.");
            Glow = config.Bind(Section, "Glow", true, "Light around the menu.");
            GlowSize = config.Bind(Section, "GlowSize", EffectSize.Medium, "How far the light reaches.");
            GlowStrength = config.Bind(Section, "GlowStrength", EffectStrength.Normal, "How bright the light is.");
            Animations = config.Bind(Section, "Animations", true, "Animate opening, closing and button presses.");
            AnimationSpeed = config.Bind(Section, "AnimationSpeed", EffectSpeed.Normal, "Speed of these animations.");
            TouchHighlight = config.Bind(Section, "TouchHighlight", true, "Outline the button your finger is about to press.");
            SeeThrough = config.Bind(Section, "SeeThrough", false, "Make the menu see-through.");
            Opacity = config.Bind(Section, "OpacityPercent", 80,
                new ConfigDescription("Opacity when the menu is see-through.", new AcceptableValueRange<int>(20, 100)));
            Speed = config.Bind(Section, "EffectSpeed", EffectSpeed.Fast, "Speed of the background, pulse and rainbow.");
            ThemeLogo = config.Bind(Section, "LogoInThemeColor", true, "Color the logo with the theme.");

            _switches = new[] { Rounded, Gradient, Background, Border, Glow, Animations, TouchHighlight, SeeThrough };
        }

        public ConfigEntry<bool> Rounded { get; }
        public ConfigEntry<EffectSize> CornerSize { get; }
        public ConfigEntry<bool> RoundButtons { get; }
        public ConfigEntry<bool> Gradient { get; }
        public ConfigEntry<GradientDirection> GradientDirection { get; }
        public ConfigEntry<EffectStrength> GradientStrength { get; }
        public ConfigEntry<bool> Background { get; }
        public ConfigEntry<BackgroundStyle> BackgroundStyle { get; }
        public ConfigEntry<EffectAmount> BackgroundAmount { get; }
        public ConfigEntry<bool> Border { get; }
        public ConfigEntry<EffectSize> BorderWidth { get; }
        public ConfigEntry<BorderColor> BorderColor { get; }
        public ConfigEntry<bool> Glow { get; }
        public ConfigEntry<EffectSize> GlowSize { get; }
        public ConfigEntry<EffectStrength> GlowStrength { get; }
        public ConfigEntry<bool> Animations { get; }
        public ConfigEntry<EffectSpeed> AnimationSpeed { get; }
        public ConfigEntry<bool> TouchHighlight { get; }
        public ConfigEntry<bool> SeeThrough { get; }
        public ConfigEntry<int> Opacity { get; }
        public ConfigEntry<EffectSpeed> Speed { get; }
        public ConfigEntry<bool> ThemeLogo { get; }

        public bool AnyOn => Array.Exists(_switches, entry => entry.Value);

        public void ToggleAll()
        {
            bool turnOff = AnyOn;
            foreach (ConfigEntry<bool> entry in _switches)
                entry.Value = !turnOff && (bool)entry.DefaultValue;
        }

        public void NextOpacity() => Opacity.Value = Settings.Next(Opacities, Opacity.Value);

        public static void Next<T>(ConfigEntry<T> entry) where T : struct, Enum
        {
            Array values = Enum.GetValues(typeof(T));
            entry.Value = (T)values.GetValue((Array.IndexOf(values, entry.Value) + 1) % values.Length)!;
        }
    }
}
