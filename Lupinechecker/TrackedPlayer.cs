using System;
using System.Collections.Generic;
using Lupinechecker.Detection;
using Lupinechecker.Menu;
using TMPro;
using UnityEngine;

namespace Lupinechecker
{
    internal sealed class TrackedPlayer : IDisposable
    {
        private const float MovedDistance = 0.002f;

        private readonly FpsTracker _fps;
        private readonly List<string> _keys = new List<string>();
        private Vector3 _lastLeftHand;
        private Vector3 _lastRightHand;
        private string _lastDescription = "";
        private NameTag? _tag;
        private Verdict _highestLogged;
        private Verdict _notified;
        private FpsFlags _reportedFlags;
        private int _reportedFps;

        public TrackedPlayer(NetPlayer netPlayer, Photon.Realtime.Player photonPlayer, RigContainer container, FpsTracker fps)
        {
            NetPlayer = netPlayer;
            PhotonPlayer = photonPlayer;
            Container = container;
            Rig = container.Rig;
            _fps = fps;
            Report = PlayerReport.Create(_keys, 0, FpsFlags.None, new KeyDatabase());
        }

        public NetPlayer NetPlayer { get; }
        public Photon.Realtime.Player PhotonPlayer { get; }
        public RigContainer Container { get; }
        public VRRig Rig { get; }
        public PlayerReport Report { get; private set; }
        public int Fps => _fps.Current;
        public string Id => PhotonPlayer.UserId ?? "";

        public string Platform =>
            PlatformName.Describe(PhotonPlayer.CustomProperties.TryGetValue("platform", out object value) ? value : null);

        public string ColorCode
        {
            get
            {
                Color color = Rig != null ? Rig.playerColor : Color.black;
                return $"{Mathf.RoundToInt(color.r * 9f)} {Mathf.RoundToInt(color.g * 9f)} {Mathf.RoundToInt(color.b * 9f)}";
            }
        }
        public bool MarkedAsCheater { get; private set; }

        public HashSet<GorillaPlayerLineButton.ButtonType> Reported { get; } = new HashSet<GorillaPlayerLineButton.ButtonType>();

        public bool FriendRequested { get; set; }

        public string Name => string.IsNullOrWhiteSpace(PhotonPlayer.NickName)
            ? $"Player {PhotonPlayer.ActorNumber}"
            : PhotonPlayer.NickName.Length > 16 ? PhotonPlayer.NickName.Substring(0, 16) : PhotonPlayer.NickName;

        public bool Update(float time, int fps, bool checkMods, KeyDatabase database, CheaterList cheaters)
        {
            _fps.AddSample(time, fps, HasMoved());
            Refresh(checkMods, database, cheaters);

            string description = string.Join("|", Report.Cheats) + "/" + string.Join("|", Report.Mods) + "/" +
                                 string.Join("|", Report.UnknownKeys);
            bool isNew = Report.Verdict != Verdict.NothingFound &&
                         (Report.Verdict > _highestLogged || description != _lastDescription);
            _lastDescription = description;
            if (Report.Verdict > _highestLogged)
                _highestLogged = Report.Verdict;
            return isNew;
        }

        public void Refresh(bool checkMods, KeyDatabase database, CheaterList cheaters)
        {
            bool marked = cheaters.Contains(Id);
            if (!(checkMods && ReadKeys()) && marked == MarkedAsCheater && _fps.Flags == _reportedFlags &&
                (_fps.Flags == FpsFlags.None || _fps.Median == _reportedFps))
                return;

            MarkedAsCheater = marked;
            _reportedFlags = _fps.Flags;
            _reportedFps = _fps.Median;
            Report = PlayerReport.Create(_keys, _fps.Median, _fps.Flags, database, MarkedAsCheater);
        }

        public Verdict? TakeNotification(bool modders, bool lowFps)
        {
            Verdict verdict = lowFps ? Report.Verdict : Report.VerdictWithoutFps;
            bool wanted = verdict == Verdict.Cheating || (modders && verdict == Verdict.Modded);
            if (!wanted || verdict <= _notified)
                return null;

            _notified = verdict;
            return verdict;
        }

        public void UpdateTag(bool show, Transform? viewer, float height, string fontName, TagSettings settings, CardStyle style)
        {
            if (!show || viewer == null || Rig == null || !Rig.gameObject.activeInHierarchy || Rig.headMesh == null)
            {
                _tag?.Hide();
                return;
            }

            TMP_FontAsset? font = MenuFonts.Get(fontName, Rig.playerText1 != null ? Rig.playerText1.font : null);
            if (_tag == null || _tag.IsDestroyed || _tag.Font != font)
            {
                _tag?.Destroy();
                _tag = new NameTag(font);
            }

            Verdict verdict = Report.Verdict;
            _tag.SetContent(Name, Rig.playerColor, Fps,
                verdict == Verdict.NothingFound ? (Color?)null : VerdictStyle.IconColor(verdict), MarkedAsCheater, settings, style);
            _tag.Place(Rig.headMesh.transform.position, height, viewer.position, Rig.scaleFactor, settings);
        }

        public void Dispose()
        {
            _tag?.Destroy();
            _tag = null;
        }

        private bool ReadKeys()
        {
            int count = 0;
            bool changed = false;
            foreach (object key in PhotonPlayer.CustomProperties.Keys)
            {
                if (!(key is string text))
                    continue;

                if (count == _keys.Count)
                {
                    _keys.Add(text);
                    changed = true;
                }
                else if (_keys[count] != text)
                {
                    _keys[count] = text;
                    changed = true;
                }

                count++;
            }

            if (count < _keys.Count)
            {
                _keys.RemoveRange(count, _keys.Count - count);
                changed = true;
            }

            return changed;
        }

        private bool HasMoved()
        {
            if (Rig.leftHandTransform == null || Rig.rightHandTransform == null)
                return false;

            Vector3 left = Rig.leftHandTransform.position;
            Vector3 right = Rig.rightHandTransform.position;
            bool moved = (left - _lastLeftHand).sqrMagnitude > MovedDistance * MovedDistance ||
                         (right - _lastRightHand).sqrMagnitude > MovedDistance * MovedDistance;
            _lastLeftHand = left;
            _lastRightHand = right;
            return moved;
        }
    }

    internal static class VerdictStyle
    {
        public static readonly Color CheaterRed = new Color(1f, 0.15f, 0.15f);

        public static Color IconColor(Verdict verdict) => verdict == Verdict.Cheating ? CheaterRed : Color(verdict);

        public static string Label(Verdict verdict)
        {
            switch (verdict)
            {
                case Verdict.Cheating: return "CHEATING";
                case Verdict.Suspicious: return "SUSPICIOUS";
                case Verdict.Modded: return "MODDED";
                default: return "";
            }
        }

        public static Color Color(Verdict verdict)
        {
            switch (verdict)
            {
                case Verdict.Cheating: return new Color(1f, 0.45f, 0.45f);
                case Verdict.Suspicious: return new Color(1f, 0.7f, 0.2f);
                case Verdict.Modded: return new Color(0.4f, 0.75f, 1f);
                default: return UnityEngine.Color.white;
            }
        }
    }
}
