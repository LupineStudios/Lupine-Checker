using System;
using System.Collections.Generic;

namespace Lupinechecker.Menu
{
    public sealed class Theme
    {
        public const int LogoPurple = 0x8A69A4;
        public const int LogoLight = 0xDEDAD8;

        public static readonly IReadOnlyList<Theme> All = new[]
        {
            new Theme("Lupine", LogoPurple, 0x2F2140, 0x5E4478, LogoLight, 0xC3A1DB, LogoLight),
            new Theme("Midnight", 0x12121A, 0x24242F, 0x3E4A7A, 0xFFFFFF, 0x8496EE),
            new Theme("Forest", 0x0E1C13, 0x1A3324, 0x2F6B45, 0xE6F7EA, 0x5FCF86),
            new Theme("Ocean", 0x0A1A26, 0x123044, 0x1F6485, 0xE3F6FF, 0x4DB8E8),
            new Theme("Crimson", 0x1E0B0F, 0x37141B, 0x8A2438, 0xFFE9EC, 0xFF5C78),
            new Theme("Sunset", 0x24120C, 0x402015, 0x94451E, 0xFFEFE0, 0xFF9A4D),
            new Theme("Candy", 0x260F20, 0x431C39, 0x9A3A7C, 0xFFE6F6, 0xFF7AD1),
            new Theme("Blackout", 0x000000, 0x161616, 0x4A4A4A, 0xFFFFFF, 0xFFFFFF),
            new Theme("Dracula", 0x191A21, 0x282A36, 0x44475A, 0xF8F8F2, 0xBD93F9),
            new Theme("Nord", 0x3B4252, 0x2E3440, 0x4C566A, 0xECEFF4, 0x88C0D0),
            new Theme("Gruvbox", 0x3C3836, 0x282828, 0x665C54, 0xEBDBB2, 0xFABD2F),
            new Theme("Tokyo Night", 0x1A1B26, 0x292E42, 0x394B70, 0xC0CAF5, 0x7AA2F7),
            new Theme("Catppuccin", 0x1E1E2E, 0x313244, 0x585B70, 0xCDD6F4, 0xCBA6F7),
            new Theme("Rose Pine", 0x191724, 0x26233A, 0x524F67, 0xE0DEF4, 0xEBBCBA),
            new Theme("Solarized", 0x073642, 0x002B36, 0x586E75, 0xFDF6E3, 0x2AA198),
            new Theme("One Dark", 0x21252B, 0x282C34, 0x3E4451, 0xABB2BF, 0x61AFEF),
            new Theme("Monokai", 0x414339, 0x272822, 0x75715E, 0xF8F8F2, 0xA6E22E),
            new Theme("SynthWave 84", 0x171520, 0x262335, 0x614D85, 0xFFFFFF, 0xFF7EDB),
            new Theme("Everforest", 0x3D484D, 0x2D353B, 0x475258, 0xD3C6AA, 0xA7C080),
            new Theme("Kanagawa", 0x16161D, 0x2A2A37, 0x2D4F67, 0xDCD7BA, 0x7E9CD8)
        };

        private Theme(string name, int panel, int button, int active, int text, int accent, int? logo = null)
        {
            Name = name;
            Panel = panel;
            Button = button;
            Active = active;
            Text = text;
            Accent = accent;
            Logo = logo ?? accent;
        }

        public string Name { get; }
        public int Panel { get; }
        public int Button { get; }

        public int Active { get; }

        public int Text { get; }

        public int Accent { get; }

        public int Logo { get; }

        public static Theme Find(string name)
        {
            foreach (Theme theme in All)
            {
                if (string.Equals(theme.Name, name.Trim(), StringComparison.OrdinalIgnoreCase))
                    return theme;
            }

            return All[0];
        }
    }
}
