namespace Lupinechecker.Menu
{
    public readonly struct ButtonArea
    {
        public ButtonArea(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public float X { get; }
        public float Y { get; }
        public float Width { get; }
        public float Height { get; }

        public bool Contains(float x, float y) =>
            x >= X - Width / 2f && x <= X + Width / 2f && y >= Y - Height / 2f && y <= Y + Height / 2f;
    }

    public sealed class PressDetector
    {
        private const float ReleaseDepth = -0.03f;
        private const float PressDepth = -0.01f;
        private const float BehindDepth = 0.06f;

        private bool _armed;

        public void Reset() => _armed = false;

        public bool Update(float z)
        {
            if (z < ReleaseDepth)
            {
                _armed = true;
                return false;
            }

            if (!_armed || z < PressDepth)
                return false;

            _armed = false;
            return z <= BehindDepth;
        }
    }
}
