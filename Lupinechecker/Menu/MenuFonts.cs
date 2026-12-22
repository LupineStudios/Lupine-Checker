using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Lupinechecker.Menu
{
    internal static class MenuFonts
    {
        public static readonly string[] Names =
        {
            "Game", "Arial", "Verdana", "Trebuchet MS", "Comic Sans MS", "Consolas", "Impact"
        };

        private static readonly Dictionary<string, TMP_FontAsset?> Loaded = new Dictionary<string, TMP_FontAsset?>();

        public static TMP_FontAsset? Get(string name, TMP_FontAsset? gameFont)
        {
            if (Array.IndexOf(Names, name) <= 0)
                return gameFont;

            if (!Loaded.TryGetValue(name, out TMP_FontAsset? font))
            {
                try
                {
                    font = TMP_FontAsset.CreateFontAsset(name, "Regular", 90);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[Lupinechecker] Could not load the font {name}: {e.Message}");
                }

                Loaded[name] = font;
            }

            return font != null ? font : gameFont;
        }
    }
}
