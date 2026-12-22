namespace Lupinechecker.Detection
{
    public static class PlatformName
    {
        private const int MaxLength = 16;

        public static string Describe(object? property)
        {
            string value = (property as string)?.Trim() ?? "";
            switch (value.ToLowerInvariant())
            {
                case "": return "Unknown";
                case "steam": return "Steam (PC)";
                case "quest": return "Quest";
                default: return value.Length > MaxLength ? value.Substring(0, MaxLength) : value;
            }
        }
    }
}
