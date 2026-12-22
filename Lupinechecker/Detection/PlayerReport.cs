using System;
using System.Collections.Generic;

namespace Lupinechecker.Detection
{
    public enum Verdict
    {
        NothingFound,
        Modded,
        Suspicious,
        Cheating
    }

    public sealed class PlayerReport
    {
        private PlayerReport(Verdict verdict, List<string> cheats, List<string> mods, List<string> unknownKeys, List<string> notes)
        {
            Verdict = verdict;
            Cheats = cheats;
            Mods = mods;
            UnknownKeys = unknownKeys;
            Notes = notes;
        }

        public Verdict Verdict { get; }
        public IReadOnlyList<string> Cheats { get; }
        public IReadOnlyList<string> Mods { get; }
        public IReadOnlyList<string> UnknownKeys { get; }
        public IReadOnlyList<string> Notes { get; }

        public Verdict VerdictWithoutFps { get; private set; }

        public static PlayerReport Create(IEnumerable<string> propertyKeys, int medianFps, FpsFlags fpsFlags, KeyDatabase database,
            bool markedAsCheater = false)
        {
            var cheats = new List<string>();
            var mods = new List<string>();
            var unknown = new List<string>();
            foreach (string key in propertyKeys)
            {
                KeyInfo info = database.Lookup(key);
                switch (info.Category)
                {
                    case KeyCategory.Cheat: AddUnique(cheats, info.Name); break;
                    case KeyCategory.Mod: AddUnique(mods, info.Name); break;
                    case KeyCategory.Unknown: AddUnique(unknown, key); break;
                }
            }

            var notes = new List<string>();
            if (markedAsCheater)
                notes.Add("on your cheater list");
            if ((fpsFlags & FpsFlags.TooHigh) != 0)
                notes.Add($"FPS too high ({medianFps})");
            if ((fpsFlags & FpsFlags.Frozen) != 0)
                notes.Add($"FPS never changes ({medianFps})");
            if ((fpsFlags & FpsFlags.Low) != 0)
                notes.Add($"FPS too low ({medianFps})");

            Verdict verdict;
            if (markedAsCheater || cheats.Count > 0 || (fpsFlags & FpsFlags.Low) != 0)
                verdict = Verdict.Cheating;
            else if ((fpsFlags & (FpsFlags.TooHigh | FpsFlags.Frozen)) != 0)
                verdict = Verdict.Suspicious;
            else if (mods.Count > 0 || unknown.Count > 0)
                verdict = Verdict.Modded;
            else
                verdict = Verdict.NothingFound;

            return new PlayerReport(verdict, cheats, mods, unknown, notes)
            {
                VerdictWithoutFps = markedAsCheater || cheats.Count > 0 ? Verdict.Cheating
                    : mods.Count > 0 || unknown.Count > 0 ? Verdict.Modded
                    : Verdict.NothingFound
            };
        }

        public string Describe()
        {
            var parts = new List<string>();
            if (Cheats.Count > 0)
                parts.Add("cheat: " + string.Join(", ", Cheats));
            parts.AddRange(Notes);
            if (Mods.Count > 0)
                parts.Add("mods: " + string.Join(", ", Mods));
            if (UnknownKeys.Count > 0)
                parts.Add("unknown keys: " + string.Join(", ", Shorten(UnknownKeys)));
            return string.Join("; ", parts);
        }

        private static void AddUnique(List<string> list, string value)
        {
            if (!list.Contains(value))
                list.Add(value);
        }

        private static IEnumerable<string> Shorten(IReadOnlyList<string> keys)
        {
            const int maxKeys = 5, maxLength = 32;
            for (int i = 0; i < Math.Min(keys.Count, maxKeys); i++)
            {
                string key = keys[i].Length > maxLength ? keys[i].Substring(0, maxLength) + "..." : keys[i];
                char[] chars = key.ToCharArray();
                for (int c = 0; c < chars.Length; c++)
                {
                    if (char.IsControl(chars[c]))
                        chars[c] = ' ';
                }

                yield return new string(chars).Trim();
            }

            if (keys.Count > maxKeys)
                yield return $"+{keys.Count - maxKeys} more";
        }
    }
}
