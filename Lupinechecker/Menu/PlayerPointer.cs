using System.Collections.Generic;
using Lupinechecker.Detection;
using UnityEngine;

namespace Lupinechecker.Menu
{
    internal sealed class PlayerPointer
    {
        private const float PressedAt = 0.5f;
        private const float BodyRadius = 0.3f;
        private const float BeamLength = 30f;

        private LineRenderer? _beam;
        private bool _triggerHeld;

        public TrackedPlayer? Target { get; private set; }

        public TrackedPlayer? Update(GorillaTagger tagger, bool fromLeftHand, IEnumerable<TrackedPlayer> players, float angle, float scale, Theme theme)
        {
            ControllerInputPoller input = ControllerInputPoller.instance;
            Transform hand = fromLeftHand ? tagger.leftHandTransform : tagger.rightHandTransform;
            if (input == null || hand == null || (fromLeftHand ? input.leftControllerGripFloat : input.rightControllerGripFloat) < PressedAt)
            {
                Hide();
                return null;
            }

            Vector3 start = hand.position;
            Vector3 direction = hand.rotation * Quaternion.Euler(angle, fromLeftHand ? 10f : -10f, 0f) * Vector3.forward;

            TrackedPlayer? target = null;
            float nearest = float.MaxValue;
            foreach (TrackedPlayer player in players)
            {
                if (player.Rig == null || player.Rig.headMesh == null || !player.Rig.gameObject.activeInHierarchy)
                    continue;

                float bodyScale = player.Rig.scaleFactor;
                Vector3 body = player.Rig.headMesh.transform.position + Vector3.down * (0.12f * bodyScale) - start;
                if (Pointer.Hits(body.x, body.y, body.z, direction.x, direction.y, direction.z, BodyRadius * bodyScale,
                        out float distance) && distance < nearest)
                {
                    nearest = distance;
                    target = player;
                }
            }

            Draw(start, start + direction * (target != null ? nearest : BeamLength), Shapes.FromHex(target != null ? theme.Text : theme.Accent), scale);
            Target = target;

            bool held = (fromLeftHand ? input.leftControllerIndexFloat : input.rightControllerIndexFloat) >= PressedAt;
            bool pulled = held && !_triggerHeld;
            _triggerHeld = held;
            return pulled ? target : null;
        }

        public void Hide()
        {
            _triggerHeld = true;
            Target = null;
            if (_beam != null)
                _beam.enabled = false;
        }

        public void Destroy()
        {
            if (_beam != null)
                Object.Destroy(_beam.gameObject);
            _beam = null;
        }

        private void Draw(Vector3 start, Vector3 end, Color color, float scale)
        {
            if (_beam == null)
            {
                _beam = new GameObject("Lupinechecker Pointer").AddComponent<LineRenderer>();
                Object.DontDestroyOnLoad(_beam.gameObject);
                _beam.positionCount = 2;
                _beam.useWorldSpace = true;
            }

            _beam.startWidth = _beam.endWidth = 0.008f * scale;
            _beam.sharedMaterial = Shapes.GetMaterial(color);
            _beam.SetPosition(0, start);
            _beam.SetPosition(1, end);
            _beam.enabled = true;
        }
    }
}
