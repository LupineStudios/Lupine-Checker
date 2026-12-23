using System;

namespace Lupinechecker.Menu
{
    public static class MenuLayout
    {
        public const float PanelWidth = 0.5f;
        public const float PanelHeight = 0.44f;
        public const float SidePanelWidth = 0.14f;
        public const float SidePanelX = PanelWidth / 2f + 0.012f + SidePanelWidth / 2f;
        public const float TitleY = 0.193f;
        public const float LogoSize = 0.046f;
        public const float LogoX = -PanelWidth / 2f + 0.006f + LogoSize / 2f;
        public const float ContentWidth = PanelWidth - 0.03f;

        public static readonly ButtonArea MainPanel = new ButtonArea(0f, 0f, PanelWidth, PanelHeight);
        public static readonly ButtonArea SidePanel = new ButtonArea(SidePanelX, 0f, SidePanelWidth, PanelHeight);

        private const float ContentTop = 0.168f;
        private const float ContentHeight = 0.373f;
        private const float MaxRowPitch = 0.045f;
        private const float Gap = 0.005f;
        private const int SingleColumnRows = 10;
        private const float CoverSize = 0.216f;
        private const float SongButtonSize = 0.075f;
        private const float SongButtonX = 0.172f;

        public static int Columns(int count) => count > SingleColumnRows ? 2 : 1;

        public static ButtonArea PlayerRow(int index, int count)
        {
            int columns = Columns(count);
            int rows = (count + columns - 1) / columns;
            return Cell(index / rows, index % rows, columns, Math.Min(MaxRowPitch, ContentHeight / rows), ContentTop);
        }

        public static ButtonArea Option(int index) => Cell(index % 2, index / 2, 2, MaxRowPitch, ContentTop);

        public static ButtonArea Third(int index) => Cell(index % 3, index / 3, 3, MaxRowPitch, ContentTop);

        public static ButtonArea Action(int row, int column) =>
            Cell(column, 0, 2, MaxRowPitch, ContentTop - ContentHeight + MaxRowPitch * (row + 1));

        public static ButtonArea BottomThird(int column) =>
            Cell(column, 0, 3, MaxRowPitch, ContentTop - ContentHeight + MaxRowPitch);

        public static ButtonArea Text(int buttonRows)
        {
            float height = ContentHeight - buttonRows * MaxRowPitch - Gap;
            return new ButtonArea(0f, ContentTop - height / 2f, ContentWidth, height);
        }

        public static readonly ButtonArea SongPanel = new ButtonArea(0f, ContentTop - 0.03f, ContentWidth, 0.06f);
        public static readonly ButtonArea Song = new ButtonArea(0f, ContentTop - 0.019f, ContentWidth - 0.02f, 0.032f);
        public static readonly ButtonArea Artist = new ButtonArea(0f, ContentTop - 0.046f, ContentWidth - 0.02f, 0.022f);
        public static readonly ButtonArea Cover = new ButtonArea(0f, ContentTop - 0.176f, CoverSize, CoverSize);
        public static readonly ButtonArea PreviousSong = new ButtonArea(-SongButtonX, Cover.Y, SongButtonSize, SongButtonSize);
        public static readonly ButtonArea NextSong = new ButtonArea(SongButtonX, Cover.Y, SongButtonSize, SongButtonSize);
        public static readonly ButtonArea PlayPause = new ButtonArea(0f, ContentTop - 0.33f, SongButtonSize, SongButtonSize);

        public static ButtonArea Tab(int index) =>
            new ButtonArea(SidePanelX, ContentTop - 0.025f - index * 0.057f, SidePanelWidth - 0.02f, 0.05f);

        private static ButtonArea Cell(int column, int row, int columns, float pitch, float top)
        {
            float width = (ContentWidth - Gap * (columns - 1)) / columns;
            float x = -ContentWidth / 2f + width / 2f + column * (width + Gap);
            return new ButtonArea(x, top - pitch * (row + 0.5f), width, pitch - Gap);
        }
    }
}
