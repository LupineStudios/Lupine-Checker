using System;
using BepInEx.Configuration;
using Lupinechecker.Detection;
using Lupinechecker.Menu;

namespace Lupinechecker
{
    internal enum ControllerButton
    {
        Y,
        X,
        B,
        A
    }

    internal enum MenuHand
    {
        Left,
        Right
    }

    internal sealed class Settings
    {
        private static readonly int[] MenuSizes = { 70, 85, 100, 115, 130, 150 };
        private static readonly int[] TextSizes = { 80, 90, 100, 110, 125, 140 };
        private static readonly int[] NotificationSizes = { 70, 85, 100, 120, 140 };
        private static readonly int[] NotificationTimes = { 2, 4, 6, 8, 10 };
        private static readonly float[] TagHeights = { 0.4f, 0.5f, 0.6f, 0.75f, 0.9f };

        private readonly ConfigEntry<string> _theme;
        private readonly ConfigEntry<string> _font;
        private readonly ConfigEntry<int> _menuSize;
        private readonly ConfigEntry<int> _textSize;
        private readonly ConfigEntry<bool> _showTags;
        private readonly ConfigEntry<bool> _notifications;
        private readonly ConfigEntry<bool> _notifyModders;
        private readonly ConfigEntry<bool> _notifyLowFps;
        private readonly ConfigEntry<bool> _notifyVibration;
        private readonly ConfigEntry<int> _notificationSeconds;
        private readonly ConfigEntry<int> _notificationSize;
        private readonly ConfigEntry<ControllerButton> _menuButton;
        private readonly ConfigEntry<MenuHand> _menuHand;
        private readonly ConfigEntry<float> _tagHeight;
        private readonly ConfigEntry<float> _pointerAngle;
        private readonly ConfigEntry<float> _fpsInterval;
        private readonly ConfigEntry<float> _modInterval;

        public Settings(ConfigFile config)
        {
            config.SaveOnConfigSet = true;
            Effects = new EffectSettings(config);
            Tags = new TagSettings(config);
            NotificationCard = new CardSettings(config, "Notifications");

            _showTags = config.Bind("Display", "ShowTags", true, "Show name tags above players.");
            _notifications = config.Bind("Display", "Notifications", true, "Show a message when a modder or cheater is found.");
            _notifyModders = config.Bind("Notifications", "Modders", true, "Also notify about modders, not only cheaters.");
            _notifyLowFps = config.Bind("Notifications", "LowFps", true, "Notify about players whose only finding is low FPS.");
            _notifyVibration = config.Bind("Notifications", "Vibration", true, "Vibrate the right controller with each notification.");
            _notificationSeconds = config.Bind("Notifications", "Seconds", 4,
                new ConfigDescription("How long a notification stays.", new AcceptableValueRange<int>(1, 30)));
            _notificationSize = config.Bind("Notifications", "SizePercent", 100,
                new ConfigDescription("Notification size.", new AcceptableValueRange<int>(50, 200)));
            _tagHeight = config.Bind("Display", "TagHeight", 0.6f, "Tag height above the head.");
            _theme = config.Bind("Display", "Theme", Menu.Theme.All[0].Name, "Menu theme.");
            _font = config.Bind("Display", "MenuFont", MenuFonts.Names[0], "Menu and name tag font: " + string.Join(", ", MenuFonts.Names) + ".");
            _menuSize = config.Bind("Display", "MenuSizePercent", 100,
                new ConfigDescription("Menu size.", new AcceptableValueRange<int>(50, 200)));
            _textSize = config.Bind("Display", "MenuTextSizePercent", 100,
                new ConfigDescription("Menu text size. Text still shrinks where it would not fit.", new AcceptableValueRange<int>(50, 200)));
            _menuButton = config.Bind("Display", "MenuButton", ControllerButton.Y,
                "Controller button that opens and closes the menu. X and Y are on the left controller, A and B on the right. With the menu on the right hand, Y becomes B and X becomes A.");
            _menuHand = config.Bind("Display", "MenuHand", MenuHand.Left, "Hand that holds the menu. The other hand presses and points.");
            _pointerAngle = config.Bind("Display", "PointerAngle", 45f,
                "How far the pointer tilts down from the hand, in degrees. Change it if the beam does not go where you point.");
            _fpsInterval = config.Bind("Detection", "FpsCheckInterval", 0.1f,
                new ConfigDescription("Seconds between FPS checks.", new AcceptableValueRange<float>(0.05f, 2f)));
            _modInterval = config.Bind("Detection", "ModCheckInterval", 0.5f,
                new ConfigDescription("Seconds between mod checks.", new AcceptableValueRange<float>(0.1f, 5f)));

            var maxFps = config.Bind("Detection", "MaxPlausibleFps", Fps.MaxPlausible,
                "Sustained FPS above this is suspicious. No common headset refreshes faster than 144 Hz.");
            var minFps = config.Bind("Detection", "CheatingBelowFps", Fps.Minimum,
                "Players whose FPS stays below this are marked as cheating.");
            var frozen = config.Bind("Detection", "FrozenFpsAfterSeconds", Fps.FrozenSeconds,
                "An FPS value that stays identical this long while the player moves is suspicious.");

            void ApplyFps()
            {
                Fps.MaxPlausible = maxFps.Value;
                Fps.Minimum = minFps.Value;
                Fps.FrozenSeconds = frozen.Value;
            }

            ApplyFps();
            config.SettingChanged += (_, __) => ApplyFps();
        }

        public FpsSettings Fps { get; } = new FpsSettings();
        public EffectSettings Effects { get; }
        public TagSettings Tags { get; }
        public CardSettings NotificationCard { get; }

        public ControllerButton MenuButton
        {
            get
            {
                if (!MenuOnRightHand)
                    return _menuButton.Value;

                switch (_menuButton.Value)
                {
                    case ControllerButton.Y: return ControllerButton.B;
                    case ControllerButton.X: return ControllerButton.A;
                    default: return _menuButton.Value;
                }
            }
        }

        public float TagHeight => _tagHeight.Value;
        public float PointerAngle => _pointerAngle.Value;
        public float FpsInterval => _fpsInterval.Value;
        public float ModInterval => _modInterval.Value;
        public int MenuSize => _menuSize.Value;
        public int TextSize => _textSize.Value;
        public string Font => _font.Value;

        public bool MenuOnRightHand
        {
            get => _menuHand.Value == MenuHand.Right;
            set => _menuHand.Value = value ? MenuHand.Right : MenuHand.Left;
        }

        public bool ShowTags
        {
            get => _showTags.Value;
            set => _showTags.Value = value;
        }

        public bool Notifications
        {
            get => _notifications.Value;
            set => _notifications.Value = value;
        }

        public bool NotifyModders
        {
            get => _notifyModders.Value;
            set => _notifyModders.Value = value;
        }

        public bool NotifyLowFps
        {
            get => _notifyLowFps.Value;
            set => _notifyLowFps.Value = value;
        }

        public bool NotifyVibration
        {
            get => _notifyVibration.Value;
            set => _notifyVibration.Value = value;
        }

        public int NotificationSeconds => _notificationSeconds.Value;
        public int NotificationSize => _notificationSize.Value;

        public Theme Theme
        {
            get => Theme.Find(_theme.Value);
            set => _theme.Value = value.Name;
        }

        public void NextTagHeight()
        {
            int next = Array.FindIndex(TagHeights, height => height > _tagHeight.Value + 0.01f);
            _tagHeight.Value = TagHeights[Math.Max(next, 0)];
        }

        public void NextMenuSize() => _menuSize.Value = Next(MenuSizes, _menuSize.Value);

        public void NextTextSize() => _textSize.Value = Next(TextSizes, _textSize.Value);

        public void NextNotificationSeconds() => _notificationSeconds.Value = Next(NotificationTimes, _notificationSeconds.Value);

        public void NextNotificationSize() => _notificationSize.Value = Next(NotificationSizes, _notificationSize.Value);

        public void NextFont()
        {
            int index = Array.IndexOf(MenuFonts.Names, _font.Value);
            _font.Value = MenuFonts.Names[(index + 1) % MenuFonts.Names.Length];
        }

        internal static int Next(int[] sizes, int current)
        {
            foreach (int size in sizes)
            {
                if (size > current)
                    return size;
            }

            return sizes[0];
        }
    }
}
