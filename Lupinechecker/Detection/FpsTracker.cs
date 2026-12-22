using System;
using System.Collections.Generic;

namespace Lupinechecker.Detection
{
    [Flags]
    public enum FpsFlags
    {
        None = 0,
        Low = 1,
        TooHigh = 2,
        Frozen = 4
    }

    public sealed class FpsSettings
    {
        public int MaxPlausible = 160;
        public int Minimum = 60;
        public float WindowSeconds = 4f;
        public float FrozenSeconds = 15f;

        public float GraceSeconds = 3f;

        public int BorderlineFps = 3;
        public float BorderlineSeconds = 6f;
    }

    public sealed class FpsTracker
    {
        private static readonly int[] RefreshRates = { 60, 72, 80, 90, 120, 144 };

        private readonly FpsSettings _settings;
        private readonly Queue<(float Time, int Fps)> _samples = new Queue<(float, int)>();
        private readonly List<int> _sorted = new List<int>();
        private float _firstData = float.NaN;
        private float _lastTime;
        private float _unchangedWhileMoving;
        private float _lowSince = float.NaN;

        public FpsTracker(FpsSettings settings) => _settings = settings;

        public int Current { get; private set; }

        public int Median { get; private set; }

        public FpsFlags Flags { get; private set; }

        public void AddSample(float time, int fps, bool moving)
        {
            if (fps <= 0)
            {
                _lastTime = time;
                return;
            }

            if (float.IsNaN(_firstData))
                _firstData = time;

            int previous = Current;
            Current = fps;
            if (time - _firstData < _settings.GraceSeconds)
            {
                _lastTime = time;
                return;
            }

            if (fps != previous)
                _unchangedWhileMoving = 0f;
            else if (moving)
                _unchangedWhileMoving += time - _lastTime;

            _lastTime = time;

            _samples.Enqueue((time, fps));
            while (time - _samples.Peek().Time > _settings.WindowSeconds)
                _samples.Dequeue();

            Evaluate(time);
        }

        private void Evaluate(float time)
        {
            _sorted.Clear();
            foreach ((float _, int fps) in _samples)
                _sorted.Add(fps);
            _sorted.Sort();
            Median = _sorted[_sorted.Count / 2];

            if (time - _samples.Peek().Time < _settings.WindowSeconds * 0.8f)
            {
                Flags = FpsFlags.None;
                _lowSince = float.NaN;
                return;
            }

            FpsFlags flags = FpsFlags.None;
            if (_sorted[_sorted.Count / 4] > _settings.MaxPlausible)
                flags |= FpsFlags.TooHigh;
            int upper = _sorted[_sorted.Count * 3 / 4];
            if (upper >= _settings.Minimum)
                _lowSince = float.NaN;
            else if (float.IsNaN(_lowSince))
                _lowSince = time;
            if (upper < _settings.Minimum - _settings.BorderlineFps || time - _lowSince >= _settings.BorderlineSeconds)
                flags |= FpsFlags.Low;

            if (_unchangedWhileMoving >= _settings.FrozenSeconds && !IsNearRefreshRate(Current))
                flags |= FpsFlags.Frozen;

            Flags = flags;
        }

        private static bool IsNearRefreshRate(int fps)
        {
            foreach (int rate in RefreshRates)
            {
                if (Math.Abs(fps - rate) <= 1)
                    return true;
            }

            return false;
        }
    }
}
