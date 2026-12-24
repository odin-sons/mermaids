using System;
using System.Collections.Generic;

namespace Siren
{
    internal sealed class Summons
    {
        internal readonly Dictionary<string, int> Counts = new Dictionary<string, int>(
            StringComparer.Ordinal
        );

        internal static Summons Parse(string value, Action<string> invalid)
        {
            var result = new Summons();
            foreach (string item in (value ?? "").Split(','))
            {
                if (string.IsNullOrWhiteSpace(item))
                    continue;
                var parts = item.Split(':');
                string name = parts[0].Trim();
                int count = 1;
                if (
                    name.Length == 0
                    || name == "Siren"
                    || name == "Player"
                    || parts.Length > 2
                    || (parts.Length == 2 && !int.TryParse(parts[1], out count))
                    || count < 1
                    || count > 12
                    || result.Counts.ContainsKey(name)
                    || result.Counts.Count >= 12
                )
                {
                    invalid(item);
                    continue;
                }
                result.Counts.Add(name, count);
            }
            return result;
        }

        internal bool Matches(string name, string prefab)
        {
            if (prefab == "Leech" && Rules.LeechName(name))
                return true;
            return name == prefab
                || (
                    name.Length == prefab.Length + 7
                    && name.StartsWith(prefab, StringComparison.Ordinal)
                    && name.EndsWith("(Clone)", StringComparison.Ordinal)
                );
        }

        internal bool Contains(string name)
        {
            foreach (var pair in Counts)
                if (Matches(name, pair.Key))
                    return true;
            return false;
        }
    }
}
