using TMPro;
using UnityEngine;

namespace Lupinechecker.Menu
{
    internal static class WorldText
    {
        public static TextMeshPro Create(Transform parent, TMP_FontAsset? font, float fontSize, TextAlignmentOptions alignment)
        {
            var text = new GameObject("Text").AddComponent<TextMeshPro>();
            text.transform.SetParent(parent, false);
            if (font != null)
                text.font = font;
            text.richText = false;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        public static void SetFont(TextMeshPro text, TMP_FontAsset? font, float fontSize)
        {
            if (font != null && text.font != font)
                text.font = font;
            text.enableAutoSizing = true;
            text.fontSizeMin = fontSize / 2f;
            text.fontSizeMax = fontSize;
            text.overflowMode = TextOverflowModes.Truncate;
        }

        public static void Set(TextMeshPro text, string value, Color color)
        {
            if (text.text != value)
                text.text = value;
            if (text.color != color)
                text.color = color;
        }
    }
}
