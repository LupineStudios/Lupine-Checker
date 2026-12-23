using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using Lupinechecker.Detection;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;
using ReportReason = GorillaPlayerLineButton.ButtonType;

namespace Lupinechecker.Menu
{
    internal sealed class HandMenu
    {
        private const float HeightAboveHand = 0.29f;
        private const float SampleHeight = MenuLayout.PanelHeight / 2f + 0.075f;

        private static readonly Tab[] Tabs = { Tab.Players, Tab.Room, Tab.Spotify, Tab.Settings };

        private readonly Settings _settings;
        private readonly RoomActions _room;
        private readonly Action<TrackedPlayer> _toggleCheater;
        private readonly Action _previewNotification;
        private readonly PressDetector _press = new PressDetector();
        private readonly PlayerPointer _pointer = new PlayerPointer();
        private readonly PlayerHighlight _highlight = new PlayerHighlight();
        private readonly SpotifyPage _spotify = new SpotifyPage();
        private readonly List<TrackedPlayer> _players = new List<TrackedPlayer>();
        private MenuCanvas? _canvas;
        private Tab _tab;
        private TrackedPlayer? _selected;
        private bool _choosingReport;
        private bool _confirmLeave;
        private SettingsPage _settingsPage;
        private float _opened;
        private NameTag? _sample;

        public HandMenu(Settings settings, RoomActions room, Action<TrackedPlayer> toggleCheater,
            Action previewNotification)
        {
            _previewNotification = previewNotification;
            _settings = settings;
            _room = room;
            _toggleCheater = toggleCheater;
        }

        private enum Tab
        {
            Players,
            Room,
            Spotify,
            Settings
        }

        private enum SettingsPage
        {
            Main,
            Themes,
            Effects,
            NameTags,
            Notifications
        }

        public bool IsOpen { get; private set; }

        public void Toggle(IEnumerable<TrackedPlayer> players)
        {
            IsOpen = !IsOpen;
            if (IsOpen)
                Open(Tab.Players);
            _press.Reset();
            _pointer.Hide();
            _highlight.Hide();
            if (IsOpen)
                Refresh(players);
        }

        public void Refresh(IEnumerable<TrackedPlayer> players)
        {
            _players.Clear();
            _players.AddRange(players);
            _players.Sort(CompareSeverity);
            if (_selected != null && !_players.Contains(_selected))
                Select(null);
            if (IsOpen)
                Draw();
        }

        public void Update(GorillaTagger tagger)
        {
            bool onRight = _settings.MenuOnRightHand;
            Transform hand = onRight ? tagger.rightHandTransform : tagger.leftHandTransform;
            GameObject fingertip = onRight ? tagger.leftHandTriggerCollider : tagger.rightHandTriggerCollider;
            if (!IsOpen && _opened <= 0f || hand == null || tagger.mainCamera == null)
                return;

            EffectSettings effects = _settings.Effects;
            float step = effects.Animations.Value ? Time.unscaledDeltaTime / EffectMath.OpenSeconds(effects.AnimationSpeed.Value) : 1f;
            _opened = Mathf.Clamp01(_opened + (IsOpen ? step : -step));
            if (_opened <= 0f)
            {
                _sample?.Hide();
                if (_canvas != null && _canvas.Root != null)
                    _canvas.Root.gameObject.SetActive(false);
                return;
            }

            VRRig? rig = tagger.offlineVRRig;
            if (_canvas == null || _canvas.Root == null)
            {
                var root = new GameObject("Lupinechecker Menu");
                Object.DontDestroyOnLoad(root);
                _canvas = new MenuCanvas(root.transform, rig != null && rig.playerText1 != null ? rig.playerText1.font : null);
                Draw();
            }

            float bodyScale = rig != null ? rig.scaleFactor : 1f;
            float scale = bodyScale * _settings.MenuSize / 100f;
            Transform menu = _canvas.Root;
            menu.localScale = Vector3.one * (scale * EffectMath.Ease(_opened));
            menu.position = hand.position + Vector3.up * (HeightAboveHand * scale);
            menu.rotation = Quaternion.LookRotation(menu.position - tagger.mainCamera.transform.position);
            menu.gameObject.SetActive(true);

            Vector3? finger = null;
            if (_opened < 1f)
                _press.Reset();
            else if (fingertip != null)
                finger = menu.InverseTransformPoint(fingertip.transform.position);

            if (finger is { } tip && _press.Update(tip.z) && _canvas.Press(tip.x, tip.y))
                Confirm(tagger, onRight);
            _canvas.Animate(effects, Time.unscaledDeltaTime, finger);
            DrawSample(menu, rig);
            if (!IsOpen)
                return;

            TrackedPlayer? picked = _pointer.Update(tagger, onRight, _players, _settings.PointerAngle, bodyScale, _settings.Theme);
            if (picked != null)
            {
                Open(Tab.Players);
                Select(picked);
                Confirm(tagger, onRight);
            }

            _highlight.Update(_pointer.Target ?? _selected, Shapes.FromHex(_settings.Theme.Accent));
        }

        public void Destroy()
        {
            _pointer.Destroy();
            _highlight.Destroy();
            _spotify.Destroy();
            _sample?.Destroy();
            if (_canvas != null && _canvas.Root != null)
                Object.Destroy(_canvas.Root.gameObject);
            _canvas = null;
        }

        private void Confirm(GorillaTagger tagger, bool withLeftHand)
        {
            tagger.StartVibration(withLeftHand, tagger.tapHapticStrength, tagger.tapHapticDuration);
            Draw();
        }

        private void Open(Tab tab)
        {
            _tab = tab;
            _confirmLeave = false;
            _settingsPage = SettingsPage.Main;
            Select(null);
        }

        private void Select(TrackedPlayer? player)
        {
            _selected = player;
            _choosingReport = false;
        }

        private void Draw()
        {
            if (_canvas == null || _canvas.Root == null)
                return;

            switch (_tab)
            {
                case Tab.Room: DrawRoom(_canvas); break;
                case Tab.Spotify:
                    Begin(_canvas, "Spotify");
                    _spotify.Draw(_canvas);
                    break;
                case Tab.Settings:
                    if (_settingsPage == SettingsPage.Themes)
                        DrawThemes(_canvas);
                    else if (_settingsPage == SettingsPage.Effects)
                        DrawEffects(_canvas);
                    else if (_settingsPage == SettingsPage.NameTags)
                        DrawNameTagSettings(_canvas);
                    else if (_settingsPage == SettingsPage.Notifications)
                        DrawNotificationSettings(_canvas);
                    else
                        DrawSettings(_canvas);
                    break;
                default:
                    if (_selected == null)
                        DrawPlayers(_canvas);
                    else if (_choosingReport)
                        DrawReport(_canvas, _selected);
                    else
                        DrawPlayer(_canvas, _selected);
                    break;
            }

            for (int i = 0; i < Tabs.Length; i++)
            {
                Tab tab = Tabs[i];
                _canvas.Button(MenuLayout.Tab(i), tab.ToString(), tab == _tab, () => Open(tab));
            }

            _canvas.End();
        }

        private void Begin(MenuCanvas canvas, string title) =>
            canvas.Begin(new MenuStyle(_settings.Theme, _settings.Effects), _settings.Font, _settings.TextSize / 100f, title);

        private void DrawPlayers(MenuCanvas canvas)
        {
            int count = _players.Count;
            Begin(canvas, count > 0 ? $"Players ({count})" : "Players");
            if (count == 0)
                canvas.Text(MenuLayout.Text(6), "No other players here.\nJoin a room to check people.");

            bool compact = MenuLayout.Columns(count) > 1;
            for (int i = 0; i < count; i++)
            {
                TrackedPlayer player = _players[i];
                Verdict verdict = player.Report.Verdict;
                string status = compact ? FpsText(player) : $"{VerdictStyle.Label(verdict)}  {FpsText(player)}".Trim();
                canvas.Row(MenuLayout.PlayerRow(i, count), player.Name, status, VerdictStyle.Color(verdict), () => Select(player));
            }
        }

        private void DrawPlayer(MenuCanvas canvas, TrackedPlayer player)
        {
            var lines = new List<string>();
            if (player.Report.Verdict != Verdict.NothingFound)
            {
                lines.Add(VerdictStyle.Label(player.Report.Verdict));
                lines.Add(player.Report.Describe().Replace("; ", "\n"));
                lines.Add("");
            }

            lines.Add($"Platform: {player.Platform}");
            lines.Add($"FPS: {FpsText(player)}");
            lines.Add($"Color: {player.ColorCode}");

            Begin(canvas, player.Name);
            canvas.Text(MenuLayout.Text(3), string.Join("\n", lines));

            bool muted = RoomActions.IsMuted(player);
            canvas.Button(MenuLayout.Action(2, 0), muted ? "Unmute" : "Mute", muted, () => _room.ToggleMute(player));
            canvas.Button(MenuLayout.Action(2, 1), "Report", player.Reported.Count > 0, () => _choosingReport = true);
            canvas.Button(MenuLayout.Action(1, 0), player.MarkedAsCheater ? "Unmark cheater" : "Mark as cheater",
                player.MarkedAsCheater, () => _toggleCheater(player));

            bool friend = RoomActions.IsFriend(player);
            canvas.Button(MenuLayout.Action(1, 1), friend ? "Friends" : player.FriendRequested ? "Request sent" : "Add friend",
                friend || player.FriendRequested, () =>
                {
                    if (!friend)
                        _room.AddFriend(player);
                });
            canvas.Button(MenuLayout.Action(0, 0), "Back", false, () => Select(null));
        }

        private void DrawReport(MenuCanvas canvas, TrackedPlayer player)
        {
            Begin(canvas, "Report");
            canvas.Text(MenuLayout.Text(3), $"Report {player.Name} to the Gorilla Tag moderators for:");
            Reason(ReportReason.Cheating, "Cheating", 2, 0);
            Reason(ReportReason.Toxicity, "Toxicity", 2, 1);
            Reason(ReportReason.HateSpeech, "Hate speech", 1, 0);
            canvas.Button(MenuLayout.Action(0, 0), "Cancel", false, () => _choosingReport = false);

            void Reason(ReportReason reason, string label, int row, int column)
            {
                bool sent = player.Reported.Contains(reason);
                canvas.Button(MenuLayout.Action(row, column), sent ? $"{label}: sent" : label, sent, () =>
                {
                    _room.Report(player, reason);
                    _choosingReport = false;
                });
            }
        }

        private void DrawRoom(MenuCanvas canvas)
        {
            string? room = RoomActions.DescribeRoom();
            Begin(canvas, "Room");
            canvas.Text(MenuLayout.Text(1), room == null ? "You are not in a room." : room + FindingsText());

            canvas.Button(MenuLayout.Action(0, 0), _room.IsBusy ? "Please wait..." : "Lobby hop", _room.IsBusy, () =>
            {
                _confirmLeave = false;
                _room.Hop();
            });

            if (room == null || _room.IsBusy)
            {
                _confirmLeave = false;
                return;
            }

            canvas.Button(MenuLayout.Action(0, 1), _confirmLeave ? "Press again to leave" : "Leave room", _confirmLeave, () =>
            {
                if (_confirmLeave)
                    _room.Leave();
                _confirmLeave = !_confirmLeave;
            });
        }

        private void DrawSettings(MenuCanvas canvas)
        {
            Begin(canvas, "Settings");
            int next = 0;
            canvas.Button(MenuLayout.Option(next++), $"Theme: {_settings.Theme.Name}...", false, () => _settingsPage = SettingsPage.Themes);
            canvas.Button(MenuLayout.Option(next++), $"Menu size: {_settings.MenuSize}%", false, _settings.NextMenuSize);
            canvas.Button(MenuLayout.Option(next++), $"Text size: {_settings.TextSize}%", false, _settings.NextTextSize);
            canvas.Button(MenuLayout.Option(next++), $"Font: {_settings.Font}", false, _settings.NextFont);
            canvas.Button(MenuLayout.Option(next++), _settings.MenuOnRightHand ? "Menu hand: right" : "Menu hand: left", false, () =>
            {
                _settings.MenuOnRightHand = !_settings.MenuOnRightHand;
                _press.Reset();
                _pointer.Hide();
            });
            Switch(canvas, MenuLayout.Option(next++), "Logo in theme color", _settings.Effects.ThemeLogo);
            canvas.Button(MenuLayout.Option(next++), "Effects...", false, () => _settingsPage = SettingsPage.Effects);
            canvas.Button(MenuLayout.Option(next++), "Name tags...", false, () => _settingsPage = SettingsPage.NameTags);
            canvas.Button(MenuLayout.Option(next), "Notifications...", false, () => _settingsPage = SettingsPage.Notifications);
        }

        private void DrawThemes(MenuCanvas canvas)
        {
            Begin(canvas, "Themes");
            for (int i = 0; i < Theme.All.Count; i++)
            {
                Theme theme = Theme.All[i];
                bool current = theme == _settings.Theme;
                canvas.Button(MenuLayout.Third(i), current ? $"> {theme.Name} <" : theme.Name, current,
                    () => _settings.Theme = theme, theme);
            }

            canvas.Button(MenuLayout.Action(0, 0), "Back", false, () => _settingsPage = SettingsPage.Main);
        }

        private void DrawEffects(MenuCanvas canvas)
        {
            EffectSettings effects = _settings.Effects;
            Begin(canvas, "Effects");
            int next = 0;
            Switch(canvas, MenuLayout.Third(next++), "Rounded", effects.Rounded);
            Choice(canvas, MenuLayout.Third(next++), "Corners", effects.CornerSize);
            Switch(canvas, MenuLayout.Third(next++), "Buttons", effects.RoundButtons);
            Switch(canvas, MenuLayout.Third(next++), "Gradient", effects.Gradient);
            Choice(canvas, MenuLayout.Third(next++), "Direction", effects.GradientDirection);
            Choice(canvas, MenuLayout.Third(next++), "Strength", effects.GradientStrength);
            Switch(canvas, MenuLayout.Third(next++), "Background", effects.Background);
            Choice(canvas, MenuLayout.Third(next++), "Style", effects.BackgroundStyle);
            Choice(canvas, MenuLayout.Third(next++), "Amount", effects.BackgroundAmount);
            Switch(canvas, MenuLayout.Third(next++), "Border", effects.Border);
            Choice(canvas, MenuLayout.Third(next++), "Width", effects.BorderWidth);
            Choice(canvas, MenuLayout.Third(next++), "Color", effects.BorderColor);
            Switch(canvas, MenuLayout.Third(next++), "Glow", effects.Glow);
            Choice(canvas, MenuLayout.Third(next++), "Size", effects.GlowSize);
            Choice(canvas, MenuLayout.Third(next++), "Strength", effects.GlowStrength);
            Switch(canvas, MenuLayout.Third(next++), "Animations", effects.Animations);
            Choice(canvas, MenuLayout.Third(next++), "Speed", effects.AnimationSpeed);
            Switch(canvas, MenuLayout.Third(next++), "Touch outline", effects.TouchHighlight);
            Switch(canvas, MenuLayout.Third(next++), "See-through", effects.SeeThrough);
            canvas.Button(MenuLayout.Third(next++), $"Opacity: {effects.Opacity.Value}%", false, effects.NextOpacity);
            Choice(canvas, MenuLayout.Third(next++), "Motion", effects.Speed);
            canvas.Button(MenuLayout.Action(0, 0), "Back", false, () => _settingsPage = SettingsPage.Main);
            canvas.Button(MenuLayout.Action(0, 1), effects.AnyOn ? "Turn all off" : "Turn on defaults", false, effects.ToggleAll);
        }

        private void DrawNameTagSettings(MenuCanvas canvas)
        {
            TagSettings tags = _settings.Tags;
            Begin(canvas, "Name tags");
            int next = 0;
            Toggle(canvas, MenuLayout.Option(next++), "Name tags", _settings.ShowTags, on => _settings.ShowTags = on);
            canvas.Button(MenuLayout.Option(next++), $"Size: {tags.Size.Value}%", false, tags.NextSize);
            canvas.Button(MenuLayout.Option(next++), $"Height: {Mathf.RoundToInt(_settings.TagHeight * 100f)} cm", false, _settings.NextTagHeight);
            Switch(canvas, MenuLayout.Option(next++), "Grow with distance", tags.Grow);
            Switch(canvas, MenuLayout.Option(next++), "FPS", tags.ShowFps);
            Switch(canvas, MenuLayout.Option(next++), "Warning icon", tags.ShowIcon);
            DrawCardSettings(canvas, next, tags, "Name in theme color");
            canvas.Button(MenuLayout.Action(0, 0), "Back", false, () => _settingsPage = SettingsPage.Main);
            canvas.Button(MenuLayout.Action(0, 1), tags.AnyOn ? "Turn all off" : "Turn on defaults", false, tags.ToggleAll);
        }

        private void DrawNotificationSettings(MenuCanvas canvas)
        {
            Begin(canvas, "Notifications");
            int next = 0;
            Toggle(canvas, MenuLayout.Option(next++), "Notifications", _settings.Notifications, on => _settings.Notifications = on);
            Toggle(canvas, MenuLayout.Option(next++), "Vibration", _settings.NotifyVibration, on => _settings.NotifyVibration = on);
            Toggle(canvas, MenuLayout.Option(next++), "Modders", _settings.NotifyModders, on => _settings.NotifyModders = on);
            Toggle(canvas, MenuLayout.Option(next++), "Low FPS", _settings.NotifyLowFps, on => _settings.NotifyLowFps = on);
            canvas.Button(MenuLayout.Option(next++), $"Time: {_settings.NotificationSeconds} seconds", false, _settings.NextNotificationSeconds);
            canvas.Button(MenuLayout.Option(next++), $"Size: {_settings.NotificationSize}%", false, _settings.NextNotificationSize);
            DrawCardSettings(canvas, next, _settings.NotificationCard, "Title in theme color");
            canvas.Button(MenuLayout.BottomThird(0), "Back", false, () => _settingsPage = SettingsPage.Main);
            canvas.Button(MenuLayout.BottomThird(1), _settings.NotificationCard.AnyOn ? "Turn all off" : "Turn on defaults", false,
                _settings.NotificationCard.ToggleAll);
            canvas.Button(MenuLayout.BottomThird(2), "Show an example", false, _previewNotification);
        }

        private static void DrawCardSettings(MenuCanvas canvas, int next, CardSettings card, string titleLabel)
        {
            Switch(canvas, MenuLayout.Option(next++), titleLabel, card.ThemeTitle);
            Switch(canvas, MenuLayout.Option(next++), "Text in theme color", card.ThemeDetails);
            Switch(canvas, MenuLayout.Option(next++), "Background", card.Background);
            canvas.Button(MenuLayout.Option(next++), $"See-through: {SeeThroughText(card.Opacity.Value)}", false, card.NextOpacity);
            Choice(canvas, MenuLayout.Option(next++), "Border", card.Border);
            Choice(canvas, MenuLayout.Option(next++), "Bar", card.Bar);
            Choice(canvas, MenuLayout.Option(next++), "Corners", card.Corners);
            Choice(canvas, MenuLayout.Option(next), "Gradient", card.Gradient);
        }

        private static string SeeThroughText(int opacity) => opacity == 0 ? "menu" : opacity == 100 ? "off" : $"{100 - opacity}%";

        private static void Toggle(MenuCanvas canvas, ButtonArea area, string label, bool on, Action<bool> set) =>
            canvas.Button(area, $"{label}: {(on ? "on" : "off")}", on, () => set(!on));

        private static void Switch(MenuCanvas canvas, ButtonArea area, string label, ConfigEntry<bool> entry) =>
            Toggle(canvas, area, label, entry.Value, on => entry.Value = on);

        private static void Choice<T>(MenuCanvas canvas, ButtonArea area, string label, ConfigEntry<T> entry) where T : struct, Enum =>
            canvas.Button(area, $"{label}: {entry.Value.ToString().ToLowerInvariant()}", false, () => EffectSettings.Next(entry));

        private void DrawSample(Transform menu, VRRig? rig)
        {
            if (!IsOpen || _tab != Tab.Settings || _settingsPage != SettingsPage.NameTags || !_settings.ShowTags)
            {
                _sample?.Hide();
                return;
            }

            TMP_FontAsset? font = MenuFonts.Get(_settings.Font, rig != null && rig.playerText1 != null ? rig.playerText1.font : null);
            if (_sample == null || _sample.IsDestroyed || _sample.Font != font)
            {
                _sample?.Destroy();
                _sample = new NameTag(font);
            }

            TagSettings tags = _settings.Tags;
            _sample.SetContent("EXAMPLE", rig != null ? rig.playerColor : Color.white, 72, VerdictStyle.IconColor(Verdict.Cheating), true,
                tags, new CardStyle(_settings.Theme, _settings.Effects, tags));
            float scale = menu.localScale.x;
            _sample.Place(menu.position + menu.up * (SampleHeight * scale), menu.rotation, scale * tags.Size.Value / 100f);
        }

        private string FindingsText()
        {
            int cheating = 0, other = 0;
            foreach (TrackedPlayer player in _players)
            {
                if (player.Report.Verdict == Verdict.Cheating)
                    cheating++;
                else if (player.Report.Verdict != Verdict.NothingFound)
                    other++;
            }

            return $"\nCheating: {cheating}   Other findings: {other}";
        }

        private static string FpsText(TrackedPlayer player) => player.Fps > 0 ? player.Fps.ToString() : "...";

        private static int CompareSeverity(TrackedPlayer a, TrackedPlayer b)
        {
            int bySeverity = b.Report.Verdict.CompareTo(a.Report.Verdict);
            return bySeverity != 0 ? bySeverity : a.PhotonPlayer.ActorNumber.CompareTo(b.PhotonPlayer.ActorNumber);
        }
    }
}
