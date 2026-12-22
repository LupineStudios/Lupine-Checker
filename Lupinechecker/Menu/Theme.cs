using System;
using System.Collections.Generic;

namespace Lupinechecker.Menu
{
    public sealed class Theme
    {
        public const int LogoPurple = 0x8A69A4;

        public static readonly IReadOnlyList<Theme> All = new[]
        {
            new Theme("Lupine", LogoPurple, 0x2F2140, 0x5E4478, 0xDEDAD8, 0xC3A1DB),
            new Theme("Midnight", 0x12121A, 0x24242F, 0x3E4A7A, 0xFFFFFF, 0x8496EE),
            new Theme("Forest", 0x0E1C13, 0x1A3324, 0x2F6B45, 0xE6F7EA, 0x5FCF86),
            new Theme("Ocean", 0x0A1A26, 0x123044, 0x1F6485, 0xE3F6FF, 0x4DB8E8),
            new Theme("Crimson", 0x1E0B0F, 0x37141B, 0x8A2438, 0xFFE9EC, 0xFF5C78),
            new Theme("Sunset", 0x24120C, 0x402015, 0x94451E, 0xFFEFE0, 0xFF9A4D),
            new Theme("Candy", 0x260F20, 0x431C39, 0x9A3A7C, 0xFFE6F6, 0xFF7AD1),
            new Theme("Blackout", 0x000000, 0x161616, 0x4A4A4A, 0xFFFFFF, 0xFFFFFF)
        };

        private Theme(string name, int panel, int button, int active, int text, int accent)
        {
            Name = name;
            Panel = panel;
            Button = button;
            Active = active;
            Text = text;
            Accent = accent;
        }

        public string Name { get; }
        public int Panel { get; }
        public int Button { get; }

        public int Active { get; }

        public int Text { get; }

        public int Accent { get; }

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
