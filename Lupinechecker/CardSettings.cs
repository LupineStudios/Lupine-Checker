using System.Collections.Generic;
using BepInEx.Configuration;
using Lupinechecker.Menu;

namespace Lupinechecker
{
    internal class CardSettings
    {
        private static readonly int[] Opacities = { 0, 40, 60, 80, 90, 100 };

        private readonly List<(ConfigEntryBase Entry, object Off)> _look = new List<(ConfigEntryBase, object)>();

        public CardSettings(ConfigFile config, string section)
        {
            Background = config.Bind(section, "Background", true, "Show the card behind the text.");
            Bar = config.Bind(section, "Bar", CardColor.Status, "Color of the bar on the left. Status is the warning color, or the player color without a warning.");
            Border = config.Bind(section, "Border", CardColor.Theme, "Color of the line around the card.");
            Corners = config.Bind(section, "Corners", CardCorners.Menu, "Corners of the card. Menu uses the same as the menu.");
            Gradient = config.Bind(section, "Gradient", CardGradient.Menu, "Color blend of the card. Menu uses the same as the menu.");
            Opacity = config.Bind(section, "OpacityPercent", 90,
                new ConfigDescription("Opacity of the card. 0 uses the same as the menu.", new AcceptableValueRange<int>(0, 100)));
            ThemeTitle = config.Bind(section, "TitleInThemeColor", false, "Use the theme color for the first line.");
            ThemeDetails = config.Bind(section, "DetailsInThemeColor", true, "Use the theme color for the second line.");

            AddLook(Background, false);
            AddLook(Bar, CardColor.Off);
            AddLook(Border, CardColor.Off);
            AddLook(Corners, CardCorners.Off);
            AddLook(Gradient, CardGradient.Off);
            AddLook(Opacity, 100);
            AddLook(ThemeTitle, false);
            AddLook(ThemeDetails, false);
        }

        public ConfigEntry<bool> Background { get; }
        public ConfigEntry<CardColor> Bar { get; }
        public ConfigEntry<CardColor> Border { get; }
        public ConfigEntry<CardCorners> Corners { get; }
        public ConfigEntry<CardGradient> Gradient { get; }
        public ConfigEntry<int> Opacity { get; }
        public ConfigEntry<bool> ThemeTitle { get; }
        public ConfigEntry<bool> ThemeDetails { get; }

        public bool AnyOn => _look.Exists(item => !item.Entry.BoxedValue.Equals(item.Off));

        public void ToggleAll()
        {
            bool turnOff = AnyOn;
            foreach ((ConfigEntryBase entry, object off) in _look)
                entry.BoxedValue = turnOff ? off : entry.DefaultValue;
        }

        public void NextOpacity() => Opacity.Value = Settings.Next(Opacities, Opacity.Value);

        protected void AddLook(ConfigEntryBase entry, object off) => _look.Add((entry, off));
    }

    internal sealed class TagSettings : CardSettings
    {
        private const string Section = "NameTags";

        private static readonly int[] Sizes = { 60, 80, 100, 125, 150 };

        public TagSettings(ConfigFile config) : base(config, Section)
        {
            Size = config.Bind(Section, "SizePercent", 100,
                new ConfigDescription("Name tag size.", new AcceptableValueRange<int>(30, 300)));
            Grow = config.Bind(Section, "GrowWithDistance", true, "Make far away name tags bigger.");
            ShowFps = config.Bind(Section, "Fps", true, "Show the FPS.");
            ShowIcon = config.Bind(Section, "WarningIcon", true, "Show the warning icon.");
            AddLook(Grow, false);
        }

        public ConfigEntry<int> Size { get; }
        public ConfigEntry<bool> Grow { get; }
        public ConfigEntry<bool> ShowFps { get; }
        public ConfigEntry<bool> ShowIcon { get; }

        public void NextSize() => Size.Value = Settings.Next(Sizes, Size.Value);
    }
}
