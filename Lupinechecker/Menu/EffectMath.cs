using System;
using UnityEngine;

namespace Lupinechecker.Menu
{
    public static class EffectMath
    {
        public const int OutlinePoints = 4 * (CornerSteps + EdgeSteps);
        public const float ButtonOpacityOverBackground = 0.95f;

        private const int CornerSteps = 6;
        private const int EdgeSteps = 8;
        private const float FullCircle = 2f * MathF.PI;
        private const float EdgeFade = 0.008f;
        private const int WaveRows = 4;
        private const int TagLayers = 4;
        private const float TagSize = 2.75f;
        private const float TagGrowsFrom = 3f;
        private const float ReadableContrast = 4.5f;

        public static float PanelRadius(EffectSize size) => Pick(size, 0.012f, 0.022f, 0.036f);
        public static float ButtonRadius(EffectSize size) => Pick(size, 0.005f, 0.01f, 0.02f);
        public static float BorderWidth(EffectSize size) => Pick(size, 0.0015f, 0.003f, 0.005f);
        public static float GlowSize(EffectSize size) => Pick(size, 0.015f, 0.03f, 0.05f);
        public static float GlowOpacity(EffectStrength strength) => Pick(strength, 0.06f, 0.15f, 0.3f);
        public static float GradientAmount(EffectStrength strength) => Pick(strength, 0.35f, 0.65f, 1f);
        public static float SpeedFactor(EffectSpeed speed) => Pick(speed, 0.5f, 1f, 2f);
        public static float OpenSeconds(EffectSpeed speed) => Pick(speed, 0.3f, 0.18f, 0.1f);

        public static int ParticleCount(EffectAmount amount, float width, float height) =>
            (int)MathF.Round(Pick(amount, 110f, 220f, 440f) * width * height);

        public static int Mix(int from, int to, float amount)
        {
            int result = 0;
            for (int shift = 16; shift >= 0; shift -= 8)
            {
                int a = (from >> shift) & 0xFF;
                int b = (to >> shift) & 0xFF;
                result |= (int)MathF.Round(a + (b - a) * amount) << shift;
            }

            return result;
        }

        public static (int Start, int End) PanelColors(Theme theme, float gradient) =>
            (theme.Panel, Mix(theme.Panel, theme.Active, gradient));

        public static (int Start, int End) ButtonColors(Theme theme, bool active, float gradient)
        {
            int color = active ? theme.Active : theme.Button;
            return (color, Mix(color, 0, gradient * 0.45f));
        }

        public static float GradientPosition(GradientDirection direction, float x, float y)
        {
            switch (direction)
            {
                case GradientDirection.Side: return x;
                case GradientDirection.Slant: return (x + 1f - y) / 2f;
                default: return 1f - y;
            }
        }

        public static float TagScale(float distance, bool grow) =>
            grow ? TagSize * Math.Clamp(distance / TagGrowsFrom, 1f, 2f) : TagSize;

        public static int TagOrder(float distance) =>
            -TagLayers * (1 + (int)MathF.Round(Math.Clamp(distance, 0f, 100f) * 20f));

        public static float CardRadius(CardCorners corners)
        {
            switch (corners)
            {
                case CardCorners.Small: return PanelRadius(EffectSize.Small);
                case CardCorners.Medium: return PanelRadius(EffectSize.Medium);
                case CardCorners.Large: return PanelRadius(EffectSize.Large);
                default: return 0f;
            }
        }

        public static Color Readable(Color color, int background)
        {
            float behind = Luminance(((background >> 16) & 0xFF) / 255f, ((background >> 8) & 0xFF) / 255f, (background & 0xFF) / 255f);
            for (int step = 0; step <= 20; step++)
            {
                float white = step / 20f;
                var lighter = new Color(color.r + (1f - color.r) * white, color.g + (1f - color.g) * white, color.b + (1f - color.b) * white, 1f);
                if ((Luminance(lighter.r, lighter.g, lighter.b) + 0.05f) / (behind + 0.05f) >= ReadableContrast)
                    return lighter;
            }

            return new Color(1f, 1f, 1f, 1f);
        }

        public static float Ease(float progress)
        {
            float left = 1f - Math.Clamp(progress, 0f, 1f);
            return 1f - left * left * left;
        }

        public static float Pop(float seconds, float duration) =>
            seconds < 0f || seconds >= duration ? 1f : 1f - 0.08f * MathF.Sin(MathF.PI * seconds / duration);

        public static float DotOpacity(float x, float y, bool hollow)
        {
            float distance = 2f * MathF.Sqrt((x - 0.5f) * (x - 0.5f) + (y - 0.5f) * (y - 0.5f));
            float edge = Math.Clamp((1f - distance) * 8f, 0f, 1f);
            return hollow ? edge * (0.2f + 0.8f * distance * distance * distance) : Math.Clamp((1f - distance) * 1.8f, 0f, 1f);
        }

        public static Vector2[] Outline(float width, float height, float radius)
        {
            radius = Math.Clamp(radius, 0f, Math.Min(width, height) / 2f);
            float x = width / 2f - radius;
            float y = height / 2f - radius;
            var centers = new[] { new Vector2(x, y), new Vector2(-x, y), new Vector2(-x, -y), new Vector2(x, -y) };
            var points = new Vector2[OutlinePoints];
            int next = 0;
            for (int corner = 0; corner < 4; corner++)
            {
                for (int step = 0; step <= CornerSteps; step++)
                    points[next++] = OnCorner(corner, step / (float)CornerSteps);

                Vector2 start = OnCorner(corner, 1f);
                Vector2 end = OnCorner((corner + 1) % 4, 0f);
                for (int step = 1; step < EdgeSteps; step++)
                {
                    float part = step / (float)EdgeSteps;
                    points[next++] = new Vector2(start.x + (end.x - start.x) * part, start.y + (end.y - start.y) * part);
                }
            }

            return points;

            Vector2 OnCorner(int corner, float part)
            {
                float angle = (corner + part) * MathF.PI / 2f;
                return new Vector2(centers[corner].x + MathF.Cos(angle) * radius, centers[corner].y + MathF.Sin(angle) * radius);
            }
        }

        public static float DistanceInside(float x, float y, float width, float height, float radius)
        {
            float dx = Math.Abs(x) - width / 2f + radius;
            float dy = Math.Abs(y) - height / 2f + radius;
            float outside = MathF.Sqrt(Math.Max(dx, 0f) * Math.Max(dx, 0f) + Math.Max(dy, 0f) * Math.Max(dy, 0f));
            return radius - outside - Math.Min(Math.Max(dx, dy), 0f);
        }

        public static Particle GetParticle(BackgroundStyle style, int index, int count, float time, float width, float height, float radius)
        {
            float a = Random(index, 1), b = Random(index, 2), c = Random(index, 3), d = Random(index, 4);
            float x, y, size, alpha;
            switch (style)
            {
                case BackgroundStyle.Snow:
                    x = a + 0.03f * MathF.Sin(time * 0.8f + d * FullCircle);
                    y = 1f - Fraction(b + time * (0.03f + 0.04f * c));
                    size = 0.004f + 0.005f * c;
                    alpha = 0.75f;
                    break;
                case BackgroundStyle.Bubbles:
                    x = a + 0.02f * MathF.Sin(time * 0.6f + d * FullCircle);
                    y = Fraction(b + time * (0.025f + 0.035f * c));
                    size = 0.01f + 0.018f * c;
                    alpha = 0.6f;
                    break;
                case BackgroundStyle.Fireflies:
                    x = 0.5f + 0.48f * MathF.Sin(time * (0.1f + 0.15f * a) + b * FullCircle);
                    y = 0.5f + 0.48f * MathF.Sin(time * (0.12f + 0.13f * c) + d * FullCircle);
                    size = 0.008f + 0.007f * c;
                    alpha = 0.15f + 0.85f * Wave(time * (0.8f + a) + d * FullCircle);
                    break;
                case BackgroundStyle.Waves:
                    int row = index % WaveRows;
                    int columns = Math.Max(1, (count + WaveRows - 1) / WaveRows);
                    x = (index / WaveRows + 0.5f) / columns;
                    y = (row + 0.5f) / WaveRows + 0.07f * MathF.Sin(x * width * 20f + time * 0.7f + row * 1.3f);
                    size = 0.006f;
                    alpha = 0.35f + 0.65f * Wave(x * width * 14f - time * 0.9f + row);
                    break;
                default:
                    x = Fraction(a + time * 0.004f * (0.5f + c));
                    y = b;
                    size = 0.003f + 0.005f * c;
                    alpha = 0.2f + 0.8f * Wave(time * (0.8f + 1.6f * d) + a * FullCircle);
                    break;
            }

            x = (x - 0.5f) * width;
            y = (y - 0.5f) * height;
            float inside = DistanceInside(x, y, width, height, radius) - size / 2f;
            return new Particle(x, y, size, alpha * Math.Clamp(inside / EdgeFade, 0f, 1f));
        }

        private static float Luminance(float r, float g, float b)
        {
            return 0.2126f * Linear(r) + 0.7152f * Linear(g) + 0.0722f * Linear(b);

            static float Linear(float value) => value <= 0.04045f ? value / 12.92f : MathF.Pow((value + 0.055f) / 1.055f, 2.4f);
        }

        private static float Wave(float angle) => 0.5f + 0.5f * MathF.Sin(angle);

        private static float Random(int index, int salt)
        {
            uint hash = (uint)(index * 374761393 + salt * 668265263);
            hash = (hash ^ (hash >> 13)) * 1274126177;
            return ((hash ^ (hash >> 16)) & 0xFFFF) / 65536f;
        }

        private static float Fraction(float value) => value - MathF.Floor(value);

        private static float Pick(Enum option, float first, float second, float third)
        {
            int index = Convert.ToInt32(option);
            return index == 0 ? first : index == 1 ? second : third;
        }
    }

    public readonly struct Particle
    {
        public Particle(float x, float y, float size, float alpha)
        {
            X = x;
            Y = y;
            Size = size;
            Alpha = alpha;
        }

        public float X { get; }
        public float Y { get; }
        public float Size { get; }
        public float Alpha { get; }
    }
}
