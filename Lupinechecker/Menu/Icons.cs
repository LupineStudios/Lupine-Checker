using System.Collections.Generic;

namespace Lupinechecker.Menu
{
    public enum Icon
    {
        None,
        Play,
        Pause,
        Next,
        Previous
    }

    public static class Icons
    {
        public static List<(float X, float Y)> GetTriangles(Icon icon)
        {
            var points = new List<(float X, float Y)>();
            switch (icon)
            {
                case Icon.Play:
                    AddArrow(points, -0.34f, 0.46f, 0.46f);
                    break;
                case Icon.Pause:
                    AddBar(points, -0.34f, -0.1f, 0.42f);
                    AddBar(points, 0.1f, 0.34f, 0.42f);
                    break;
                case Icon.Next:
                    AddArrow(points, -0.46f, -0.05f, 0.36f);
                    AddArrow(points, -0.05f, 0.36f, 0.36f);
                    AddBar(points, 0.36f, 0.46f, 0.36f);
                    break;
                case Icon.Previous:
                    points = GetTriangles(Icon.Next);
                    points.Reverse();
                    for (int i = 0; i < points.Count; i++)
                        points[i] = (-points[i].X, points[i].Y);
                    break;
            }

            return points;
        }

        private static void AddArrow(List<(float, float)> points, float left, float right, float height)
        {
            points.Add((left, height));
            points.Add((right, 0f));
            points.Add((left, -height));
        }

        private static void AddBar(List<(float, float)> points, float left, float right, float height)
        {
            points.Add((left, height));
            points.Add((right, height));
            points.Add((right, -height));
            points.Add((left, height));
            points.Add((right, -height));
            points.Add((left, -height));
        }
    }
}
