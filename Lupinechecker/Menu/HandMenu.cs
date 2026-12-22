using System;
using System.Collections.Generic;
using Lupinechecker.Detection;
using UnityEngine;
using Object = UnityEngine.Object;
using ReportReason = GorillaPlayerLineButton.ButtonType;

namespace Lupinechecker.Menu
{
    internal sealed class HandMenu
    {
        private const float HeightAboveHand = 0.29f;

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
        private bool _notificationSettings;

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

        public bool IsOpen { get; private set; }

        public void Toggle(IEnumerable<TrackedPlayer> players)
        {
            IsOpen = !IsOpen;
            Open(Tab.Players);
            _press.Reset();
            _pointer.Hide();
            _highlight.Hide();
            if (IsOpen)
                Refresh(players);
            else if (_canvas != null && _canvas.Root != null)
                _canvas.Root.gameObject.SetActive(false);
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
            if (!IsOpen || tagger.leftHandTransform == null || tagger.mainCamera == null)
                return;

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
            menu.localScale = Vector3.one * scale;
            menu.position = tagger.leftHandTransform.position + Vector3.up * (HeightAboveHand * scale);
            menu.rotation = Quaternion.LookRotation(menu.position - tagger.mainCamera.transform.position);
            menu.gameObject.SetActive(true);

            if (tagger.rightHandTriggerCollider != null)
            {
                Vector3 finger = menu.InverseTransformPoint(tagger.rightHandTriggerCollider.transform.position);
                if (_press.Update(finger.z) && _canvas.Press(finger.x, finger.y))
                    Confirm(tagger);
            }

            TrackedPlayer? picked = _pointer.Update(tagger, _players, _settings.PointerAngle, bodyScale, _settings.Theme);
            if (picked != null)
            {
                Open(Tab.Players);
                Select(picked);
                Confirm(tagger);
            }

            _highlight.Update(_pointer.Target ?? _selected, Shapes.FromHex(_settings.Theme.Accent));
        }

        public void Destroy()
        {
            _pointer.Destroy();
            _highlight.Destroy();
            _spotify.Destroy();
            if (_canvas != null && _canvas.Root != null)
                Object.Destroy(_canvas.Root.gameObject);
            _canvas = null;
        }

        private void Confirm(GorillaTagger tagger)
        {
            tagger.StartVibration(false, tagger.tapHapticStrength, tagger.tapHapticDuration);
            Draw();
        }

        private void Open(Tab tab)
        {
            _tab = tab;
            _confirmLeave = false;
            _notificationSettings = false;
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
                    if (_notificationSettings)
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
            canvas.Begin(_settings.Theme, _settings.Font, _settings.TextSize / 100f, title);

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
            lines.Add($"ID: {player.Id}");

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
            foreach (Theme theme in Theme.All)
            {
                bool current = theme == _settings.Theme;
                canvas.Button(MenuLayout.Option(next++), current ? $"> {theme.Name} <" : theme.Name, current,
                    () => _settings.Theme = theme, theme);
            }

            canvas.Button(MenuLayout.Option(next++), $"Menu size: {_settings.MenuSize}%", false, _settings.NextMenuSize);
            canvas.Button(MenuLayout.Option(next++), $"Text size: {_settings.TextSize}%", false, _settings.NextTextSize);
            canvas.Button(MenuLayout.Option(next++), $"Font: {_settings.Font}", false, _settings.NextFont);
            canvas.Button(MenuLayout.Option(next++), _settings.ShowTags ? "Name tags: on" : "Name tags: off", _settings.ShowTags,
                () => _settings.ShowTags = !_settings.ShowTags);
            canvas.Button(MenuLayout.Option(next), "Notifications...", false, () => _notificationSettings = true);
        }

        private void DrawNotificationSettings(MenuCanvas canvas)
        {
            Begin(canvas, "Notifications");
            int next = 0;
            Switch("Notifications", _settings.Notifications, on => _settings.Notifications = on);
            Switch("Vibration", _settings.NotifyVibration, on => _settings.NotifyVibration = on);
            Switch("Modders", _settings.NotifyModders, on => _settings.NotifyModders = on);
            Switch("Low FPS", _settings.NotifyLowFps, on => _settings.NotifyLowFps = on);
            canvas.Button(MenuLayout.Option(next++), $"Time: {_settings.NotificationSeconds} seconds", false, _settings.NextNotificationSeconds);
            canvas.Button(MenuLayout.Option(next++), $"Size: {_settings.NotificationSize}%", false, _settings.NextNotificationSize);
            canvas.Button(MenuLayout.Option(next), "Show an example", false, _previewNotification);
            canvas.Button(MenuLayout.Action(0, 0), "Back", false, () => _notificationSettings = false);

            void Switch(string label, bool on, Action<bool> set) =>
                canvas.Button(MenuLayout.Option(next++), $"{label}: {(on ? "on" : "off")}", on, () => set(!on));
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
