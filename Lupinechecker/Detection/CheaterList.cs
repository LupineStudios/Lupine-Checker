using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Lupinechecker.Detection
{
    public sealed class CheaterList
    {
        private readonly HashSet<string> _ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private DateTime _loadedVersion;

        public CheaterList(string folder) => FilePath = Path.Combine(folder, "cheaters.txt");

        public string FilePath { get; }
        public int Count => _ids.Count;

        public void Initialize()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            if (!File.Exists(FilePath))
                File.WriteAllText(FilePath, "# Players marked as cheaters: player ID | name | date\n");
            Load();
        }

        public bool Contains(string? id) => !string.IsNullOrWhiteSpace(id) && _ids.Contains(id!.Trim());

        public void ReloadIfChanged()
        {
            if (File.Exists(FilePath) && File.GetLastWriteTimeUtc(FilePath) != _loadedVersion)
                Load();
        }

        public void Add(string id, string name, DateTime date)
        {
            ReloadIfChanged();
            if (string.IsNullOrWhiteSpace(id) || Contains(id))
                return;

            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            string existing = File.Exists(FilePath) ? File.ReadAllText(FilePath) : "";
            string separator = existing.Length > 0 && !existing.EndsWith("\n") ? "\n" : "";
            File.AppendAllText(FilePath, $"{separator}{id.Trim()} | {Clean(name)} | {date:yyyy-MM-dd}\n");
            Load();
        }

        public void Remove(string id)
        {
            if (!File.Exists(FilePath))
                return;

            var kept = new List<string>();
            foreach (string line in File.ReadAllLines(FilePath))
            {
                if (!string.Equals(ParseId(line), id.Trim(), StringComparison.OrdinalIgnoreCase))
                    kept.Add(line);
            }

            File.WriteAllLines(FilePath, kept);
            Load();
        }

        private void Load()
        {
            DateTime version = File.GetLastWriteTimeUtc(FilePath);
            string[] lines = File.ReadAllLines(FilePath);
            _ids.Clear();
            foreach (string line in lines)
            {
                if (ParseId(line) is { } id)
                    _ids.Add(id);
            }

            _loadedVersion = version;
        }

        private static string? ParseId(string line)
        {
            string id = line.Split('|')[0].Trim();
            return id.Length == 0 || id.StartsWith("#") ? null : id;
        }

        private static string Clean(string name)
        {
            var result = new StringBuilder(name.Length);
            foreach (char c in name)
                result.Append(char.IsControl(c) || c == '|' || c == '\u2028' || c == '\u2029' ? ' ' : c);
            return result.ToString().Trim();
        }
    }
}
