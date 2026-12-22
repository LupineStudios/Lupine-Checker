using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Lupinechecker.Detection
{
    public enum KeyCategory
    {
        Unknown,
        Vanilla,
        Mod,
        Cheat
    }

    public readonly struct KeyInfo
    {
        public KeyInfo(KeyCategory category, string name)
        {
            Category = category;
            Name = name;
        }

        public KeyCategory Category { get; }
        public string Name { get; }
    }

    public sealed class KeyDatabase
    {
        private readonly Dictionary<string, KeyInfo> _keys = new Dictionary<string, KeyInfo>(StringComparer.Ordinal);
        private readonly List<(string Text, KeyInfo Info)> _partial = new List<(string, KeyInfo)>();

        public int Count => _keys.Count + _partial.Count;

        public List<string> Load(TextReader reader)
        {
            var rejected = new List<string>();
            while (reader.ReadLine() is { } line)
            {
                if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("#"))
                    continue;

                string[] parts = line.Split(new[] { '|' }, 3);
                string key = parts.Length > 1 ? Normalize(parts[1]) : "";
                if (key.Length == 0 || !TryParseCategory(parts[0], out KeyCategory category))
                {
                    rejected.Add(line);
                    continue;
                }

                string name = parts.Length > 2 ? parts[2].Trim() : "";
                var info = new KeyInfo(category, name.Length > 0 ? name : parts[1].Trim());
                if (key.Length > 2 && key[0] == '*' && key[key.Length - 1] == '*')
                    _partial.Insert(0, (key.Substring(1, key.Length - 2), info));
                else
                    _keys[key] = info;
            }

            return rejected;
        }

        public KeyInfo Lookup(string key)
        {
            string normalized = Normalize(key);
            if (_keys.TryGetValue(normalized, out KeyInfo exact))
                return exact;

            foreach ((string text, KeyInfo info) in _partial)
            {
                if (normalized.Contains(text))
                    return info;
            }

            return new KeyInfo(KeyCategory.Unknown, key);
        }

        private static bool TryParseCategory(string text, out KeyCategory category)
        {
            switch (text.Trim().ToLowerInvariant())
            {
                case "vanilla": category = KeyCategory.Vanilla; return true;
                case "mod": category = KeyCategory.Mod; return true;
                case "cheat": category = KeyCategory.Cheat; return true;
                default: category = KeyCategory.Unknown; return false;
            }
        }

        private static string Normalize(string key)
        {
            var result = new StringBuilder(key.Length);
            foreach (char c in key)
            {
                if (!char.IsWhiteSpace(c))
                    result.Append(char.ToLowerInvariant(c));
                else if (result.Length > 0 && result[result.Length - 1] != ' ')
                    result.Append(' ');
            }

            return result.ToString().TrimEnd();
        }
    }
}
