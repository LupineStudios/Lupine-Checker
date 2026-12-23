using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using HarmonyLib;
using Lupinechecker.Detection;
using Lupinechecker.Menu;
using UnityEngine;

namespace Lupinechecker
{
    [BepInPlugin(Guid, "Lupinechecker", "1.6.1")]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "lupinechecker";

        private const float MenuRedrawSeconds = 0.25f;
        private const float CheaterReloadSeconds = 1f;

        private readonly KeyDatabase _database = new KeyDatabase();
        private readonly Dictionary<int, TrackedPlayer> _players = new Dictionary<int, TrackedPlayer>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly List<int> _gone = new List<int>();

        private readonly NotificationQueue _notifications = new NotificationQueue();

        private AccessTools.FieldRef<VRRig, int>? _rigFps;
        private Settings _settings = null!;
        private CheaterList _cheaters = null!;
        private HandMenu _menu = null!;
        private NotificationView _notificationView = null!;
        private bool _menuButtonHeld;
        private float _nextScan;
        private float _nextModCheck;
        private float _nextRedraw;
        private float _nextCheaterReload;
        private bool _scanFailed;

        private void Awake()
        {
            _settings = new Settings(Config);
            LoadDatabase();
            LoadCheaters();
            _menu = new HandMenu(_settings, new RoomActions(Logger), ToggleCheater, PreviewNotification);
            _notificationView = new NotificationView(_settings);

            try
            {
                _rigFps = AccessTools.FieldRefAccess<VRRig, int>("fps");
            }
            catch (Exception e)
            {
                Logger.LogError($"VRRig.fps not found, probably after a game update. FPS checks are off. {e.Message}");
            }

            Logger.LogInfo($"Ready with {_database.Count} known property keys and {_cheaters.Count} marked cheaters. Menu button: {_settings.MenuButton}");
        }

        private void LoadCheaters()
        {
            _cheaters = new CheaterList(Path.Combine(Paths.GameRootPath, "Lupine", "Cheaters"));
            try
            {
                _cheaters.Initialize();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Logger.LogError($"Could not open {_cheaters.FilePath}: {e.Message}");
            }
        }

        private void ToggleCheater(TrackedPlayer player)
        {
            if (player.Id.Length == 0)
            {
                Logger.LogWarning($"{player.Name} has no player ID yet, so they cannot be marked.");
                return;
            }

            try
            {
                if (_cheaters.Contains(player.Id))
                    _cheaters.Remove(player.Id);
                else
                    _cheaters.Add(player.Id, player.Name, DateTime.Now);
                player.Refresh(true, _database, _cheaters);
                player.TakeNotification(true, true);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Logger.LogError($"Could not update {_cheaters.FilePath}: {e.Message}");
            }
        }

        private void LoadDatabase()
        {
            using (Stream stream = typeof(Plugin).Assembly.GetManifestResourceStream("keys.txt")!)
            using (var reader = new StreamReader(stream))
                _database.Load(reader);

            string userFile = Path.Combine(Paths.ConfigPath, "Lupinechecker.keys.txt");
            try
            {
                if (!File.Exists(userFile))
                {
                    File.WriteAllText(userFile,
                        "# Your own entries, loaded on game start. They override the built-in ones.\n" +
                        "# Format: category|property key|display name     (category: vanilla, mod or cheat)\n" +
                        "# Use \"vanilla\" to ignore a key. Example:\n" +
                        "# mod|SomeModVersion|Some Mod\n");
                    return;
                }

                using (var reader = new StreamReader(userFile))
                {
                    foreach (string line in _database.Load(reader))
                        Logger.LogWarning($"Ignored a line in {Path.GetFileName(userFile)}: {line}");
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Logger.LogWarning($"Could not use {userFile}: {e.Message}");
            }
        }

        private void Update()
        {
            bool held = IsMenuButtonHeld();
            if (held && !_menuButtonHeld)
                _menu.Toggle(_players.Values);
            _menuButtonHeld = held;

            if (Time.unscaledTime < _nextScan)
                return;
            _nextScan = Time.unscaledTime + _settings.FpsInterval;

            try
            {
                Scan(Time.unscaledTime);
                if (Time.unscaledTime >= _nextRedraw)
                {
                    _nextRedraw = Time.unscaledTime + MenuRedrawSeconds;
                    _menu.Refresh(_players.Values);
                }

                _scanFailed = false;
            }
            catch (Exception e)
            {
                if (!_scanFailed)
                    Logger.LogError($"Scan failed: {e}");
                _scanFailed = true;
            }
        }

        private void LateUpdate()
        {
            GorillaTagger tagger = GorillaTagger.Instance;
            if (tagger != null)
            {
                _menu.Update(tagger);
                _notificationView.Update(tagger, _notifications, Time.unscaledTime, _menu.IsOpen && _settings.MenuOnRightHand);
            }

            GameObject? viewer = tagger != null ? tagger.mainCamera : null;
            var style = new CardStyle(_settings.Theme, _settings.Effects, _settings.Tags);
            foreach (TrackedPlayer player in _players.Values)
                player.UpdateTag(_settings.ShowTags, viewer != null ? viewer.transform : null, _settings.TagHeight, _settings.Font, _settings.Tags, style);
        }

        private void OnDestroy()
        {
            _menu.Destroy();
            _notificationView.Destroy();
            ClearPlayers();
        }

        private bool IsMenuButtonHeld()
        {
            ControllerInputPoller input = ControllerInputPoller.instance;
            if (input == null)
                return false;

            switch (_settings.MenuButton)
            {
                case ControllerButton.X: return input.leftControllerPrimaryButton;
                case ControllerButton.A: return input.rightControllerPrimaryButton;
                case ControllerButton.B: return input.rightControllerSecondaryButton;
                default: return input.leftControllerSecondaryButton;
            }
        }

        private void Scan(float time)
        {
            if (NetworkSystem.Instance == null || !NetworkSystem.Instance.InRoom)
            {
                if (_players.Count > 0)
                    _notifications.Clear();
                ClearPlayers();
                return;
            }

            if (time >= _nextCheaterReload)
            {
                _nextCheaterReload = time + CheaterReloadSeconds;
                _cheaters.ReloadIfChanged();
            }

            bool modsDue = time >= _nextModCheck;
            if (modsDue)
                _nextModCheck = time + _settings.ModInterval;

            _seen.Clear();
            foreach (RigContainer container in VRRigCache.ActiveRigContainers)
            {
                if (container == null || container.Rig == null)
                    continue;

                NetPlayer netPlayer = container.Creator;
                if (netPlayer == null || netPlayer.IsNull || netPlayer.IsLocal)
                    continue;

                Photon.Realtime.Player photonPlayer = netPlayer.GetPlayerRef();
                if (photonPlayer == null)
                    continue;

                int actor = photonPlayer.ActorNumber;
                _seen.Add(actor);

                if (_players.TryGetValue(actor, out TrackedPlayer? player) &&
                    (player.PhotonPlayer != photonPlayer || player.Rig != container.Rig))
                {
                    player.Dispose();
                    player = null;
                }

                bool isNew = player == null;
                if (player == null)
                {
                    if (_rigFps != null)
                        _rigFps(container.Rig) = 0;
                    player = new TrackedPlayer(netPlayer, photonPlayer, container, new FpsTracker(_settings.Fps));
                    _players[actor] = player;
                }

                int fps = _rigFps != null ? _rigFps(container.Rig) : 0;
                if (player.Update(time, fps, modsDue || isNew, _database, _cheaters))
                    LogFinding(player);
                if (player.TakeNotification(_settings.NotifyModders, _settings.NotifyLowFps) is { } verdict && _settings.Notifications)
                    Notify(player, verdict);
            }

            RemoveMissingPlayers();
        }

        private void Notify(TrackedPlayer player, Verdict verdict)
        {
            bool cheating = verdict == Verdict.Cheating;
            _notifications.Add(new Notification($"{player.Name} {(cheating ? "is cheating" : "has mods")}", player.Report.Describe(), cheating));
        }

        private void PreviewNotification()
        {
            _notifications.Clear();
            _notifications.Add(new Notification("Example is cheating", "This is what a notification looks like", true));
        }

        private void LogFinding(TrackedPlayer player)
        {
            string message = $"{player.Name}: {player.Report.Verdict} - {player.Report.Describe()}";
            if (player.Report.Verdict >= Verdict.Suspicious)
                Logger.LogWarning(message);
            else
                Logger.LogInfo(message);
        }

        private void RemoveMissingPlayers()
        {
            _gone.Clear();
            foreach (int actor in _players.Keys)
            {
                if (!_seen.Contains(actor))
                    _gone.Add(actor);
            }

            foreach (int actor in _gone)
            {
                _players[actor].Dispose();
                _players.Remove(actor);
            }
        }

        private void ClearPlayers()
        {
            foreach (TrackedPlayer player in _players.Values)
                player.Dispose();
            _players.Clear();
        }
    }
}
