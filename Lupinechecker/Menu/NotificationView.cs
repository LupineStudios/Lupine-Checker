using System.Collections.Generic;
using Lupinechecker.Detection;
using TMPro;
using UnityEngine;

namespace Lupinechecker.Menu
{
    internal sealed class NotificationView
    {
        private const float Width = 0.34f;
        private const float Gap = 0.006f;
        private const float HandGap = 0.07f;
        private const float RightPadding = 0.013f;
        private const float BelowMenu = 0.18f;
        private const int CardOrder = 10;

        private readonly Settings _settings;
        private readonly List<Entry> _cards = new List<Entry>();
        private GameObject? _root;
        private int _shown;

        public NotificationView(Settings settings) => _settings = settings;

        public void Update(GorillaTagger tagger, NotificationQueue queue, float time, bool belowMenu)
        {
            queue.Seconds = _settings.NotificationSeconds;
            IReadOnlyList<Notification> notifications = queue.Visible(time);
            if (notifications.Count == 0 || tagger.mainCamera == null || tagger.rightHandTransform == null)
            {
                if (_root != null)
                    _root.SetActive(false);
                return;
            }

            VRRig? rig = tagger.offlineVRRig;
            if (_root == null)
            {
                _root = new GameObject("Lupinechecker Notifications");
                Object.DontDestroyOnLoad(_root);
                _cards.Clear();
                for (int i = 0; i < NotificationQueue.MaxVisible; i++)
                    _cards.Add(new Entry(_root.transform, new Vector3(0f, i * (Card.Height + Gap), 0f)));
            }

            Place(_root, tagger.rightHandTransform.position, tagger.mainCamera.transform,
                (rig != null ? rig.scaleFactor : 1f) * _settings.NotificationSize / 100f, belowMenu);
            if (_shown != queue.Shown)
            {
                _shown = queue.Shown;
                if (_settings.NotifyVibration)
                    tagger.StartVibration(false, tagger.tapHapticStrength, tagger.tapHapticDuration * 2f);
            }

            TMP_FontAsset? font = MenuFonts.Get(_settings.Font, rig != null && rig.playerText1 != null ? rig.playerText1.font : null);
            var style = new CardStyle(_settings.Theme, _settings.Effects, _settings.NotificationCard);
            for (int i = 0; i < _cards.Count; i++)
                _cards[i].Show(i < notifications.Count ? notifications[i] : null, style, font);
        }

        public void Destroy()
        {
            if (_root != null)
                Object.Destroy(_root);
            _root = null;
        }

        private static void Place(GameObject root, Vector3 hand, Transform head, float scale, bool belowMenu)
        {
            Vector3 outward = Vector3.Cross(Vector3.up, hand - head.position).normalized;
            Transform cards = root.transform;
            cards.position = hand + outward * ((Width / 2f + HandGap) * scale);
            if (belowMenu)
                cards.position += Vector3.down * (BelowMenu * scale);
            cards.rotation = Quaternion.LookRotation(cards.position - head.position);
            cards.localScale = Vector3.one * scale;
            root.SetActive(true);
        }

        private sealed class Entry
        {
            private readonly GameObject _root;
            private readonly Card _card;
            private readonly TextMeshPro _title;
            private readonly TextMeshPro _detail;
            private (TMP_FontAsset?, bool)? _look;

            public Entry(Transform parent, Vector3 position)
            {
                _root = new GameObject("Notification");
                _root.transform.SetParent(parent, false);
                _root.transform.localPosition = position;
                _card = new Card(_root.transform, CardOrder);
                _title = _card.CreateLine(null, Card.TitleSize);
                _detail = _card.CreateLine(null, Card.DetailSize);
            }

            public void Show(Notification? notification, CardStyle style, TMP_FontAsset? font)
            {
                _root.SetActive(notification != null);
                if (notification == null)
                    return;

                Verdict verdict = notification.Cheating ? Verdict.Cheating : Verdict.Modded;
                _card.Draw(style, Width, Card.Height, VerdictStyle.IconColor(verdict));
                WorldText.SetFont(_title, font, Card.TitleSize);
                WorldText.SetFont(_detail, font, Card.DetailSize);
                if (_look != (font, !style.HasBackground))
                {
                    _look = (font, !style.HasBackground);
                    WorldText.SetOutlined(_title, !style.HasBackground);
                    WorldText.SetOutlined(_detail, !style.HasBackground);
                }

                Place(_title, Card.TitleY, Card.LeftPadding(style));
                Place(_detail, Card.DetailY, Card.LeftPadding(style));
                WorldText.Set(_title, notification.Title, style.Title(VerdictStyle.Color(verdict)));
                WorldText.Set(_detail, notification.Detail, style.Details);
            }

            private static void Place(TextMeshPro line, float y, float leftPadding)
            {
                float width = Width - leftPadding - RightPadding;
                line.rectTransform.sizeDelta = new Vector2(width, Card.Height / 2f);
                line.transform.localPosition = new Vector3((leftPadding - RightPadding) / 2f, y, Card.TextDepth);
            }
        }
    }
}
