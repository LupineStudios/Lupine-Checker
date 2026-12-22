using System.Collections.Generic;
using Lupinechecker.Detection;
using TMPro;
using UnityEngine;

namespace Lupinechecker.Menu
{
    internal sealed class NotificationView
    {
        private const float Width = 0.34f;
        private const float Height = 0.055f;
        private const float Gap = 0.006f;
        private const float BarWidth = 0.006f;
        private const float HandGap = 0.07f;

        private readonly Settings _settings;
        private readonly List<Card> _cards = new List<Card>();
        private GameObject? _root;
        private int _shown;

        public NotificationView(Settings settings) => _settings = settings;

        public void Update(GorillaTagger tagger, NotificationQueue queue, float time)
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
                    _cards.Add(new Card(_root.transform, new Vector3(0f, i * (Height + Gap), 0f)));
            }

            Place(_root, tagger.rightHandTransform.position, tagger.mainCamera.transform,
                (rig != null ? rig.scaleFactor : 1f) * _settings.NotificationSize / 100f);
            if (_shown != queue.Shown)
            {
                _shown = queue.Shown;
                if (_settings.NotifyVibration)
                    tagger.StartVibration(false, tagger.tapHapticStrength, tagger.tapHapticDuration * 2f);
            }

            TMP_FontAsset? font = MenuFonts.Get(_settings.Font, rig != null && rig.playerText1 != null ? rig.playerText1.font : null);
            for (int i = 0; i < _cards.Count; i++)
                _cards[i].Show(i < notifications.Count ? notifications[i] : null, _settings.Theme, font);
        }

        public void Destroy()
        {
            if (_root != null)
                Object.Destroy(_root);
            _root = null;
        }

        private static void Place(GameObject root, Vector3 hand, Transform head, float scale)
        {
            Vector3 outward = Vector3.Cross(Vector3.up, hand - head.position).normalized;
            Transform cards = root.transform;
            cards.position = hand + outward * ((Width / 2f + HandGap) * scale);
            cards.rotation = Quaternion.LookRotation(cards.position - head.position);
            cards.localScale = Vector3.one * scale;
            root.SetActive(true);
        }

        private sealed class Card
        {
            private readonly GameObject _root;
            private readonly MeshRenderer _background;
            private readonly MeshRenderer _bar;
            private readonly TextMeshPro _title;
            private readonly TextMeshPro _detail;

            public Card(Transform parent, Vector3 position)
            {
                _root = new GameObject("Card");
                _root.transform.SetParent(parent, false);
                _root.transform.localPosition = position;
                _background = Shapes.CreateQuad(_root.transform, Vector3.zero, Width, Height);
                _bar = Shapes.CreateQuad(_root.transform, new Vector3((BarWidth - Width) / 2f, 0f, -0.001f), BarWidth, Height);
                _title = CreateLine(0.012f, 0.028f);
                _detail = CreateLine(-0.013f, 0.022f);
            }

            public void Show(Notification? notification, Theme theme, TMP_FontAsset? font)
            {
                _root.SetActive(notification != null);
                if (notification == null)
                    return;

                Verdict verdict = notification.Cheating ? Verdict.Cheating : Verdict.Modded;
                Shapes.SetColor(_background, Shapes.FromHex(theme.Button));
                Shapes.SetColor(_bar, VerdictStyle.IconColor(verdict));
                WorldText.SetFont(_title, font, 0.2f);
                WorldText.SetFont(_detail, font, 0.15f);
                WorldText.Set(_title, notification.Title, VerdictStyle.Color(verdict));
                WorldText.Set(_detail, notification.Detail, Shapes.FromHex(theme.Text));
            }

            private TextMeshPro CreateLine(float y, float height)
            {
                TextMeshPro text = WorldText.Create(_root.transform, null, 0.2f, TextAlignmentOptions.Left);
                text.rectTransform.sizeDelta = new Vector2(Width - 0.03f, height);
                text.transform.localPosition = new Vector3(BarWidth / 2f, y, -0.002f);
                return text;
            }
        }
    }
}
