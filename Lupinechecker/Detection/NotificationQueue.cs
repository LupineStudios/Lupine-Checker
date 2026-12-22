using System.Collections.Generic;

namespace Lupinechecker.Detection
{
    public sealed class Notification
    {
        public Notification(string title, string detail, bool cheating)
        {
            Title = title;
            Detail = detail;
            Cheating = cheating;
        }

        public string Title { get; }
        public string Detail { get; }
        public bool Cheating { get; }
        public float HideAt { get; internal set; }
    }

    public sealed class NotificationQueue
    {
        public const int MaxVisible = 3;

        private readonly List<Notification> _waiting = new List<Notification>();
        private readonly List<Notification> _visible = new List<Notification>();

        public float Seconds { get; set; } = 4f;

        public int Shown { get; private set; }

        public void Add(Notification notification)
        {
            int index = _waiting.Count;
            while (notification.Cheating && index > 0 && !_waiting[index - 1].Cheating)
                index--;
            _waiting.Insert(index, notification);
        }

        public IReadOnlyList<Notification> Visible(float time)
        {
            _visible.RemoveAll(n => time >= n.HideAt);
            while (_visible.Count < MaxVisible && _waiting.Count > 0)
            {
                Notification next = _waiting[0];
                _waiting.RemoveAt(0);
                next.HideAt = time + Seconds;
                _visible.Add(next);
                Shown++;
            }

            return _visible;
        }

        public void Clear()
        {
            _waiting.Clear();
            _visible.Clear();
        }
    }
}
