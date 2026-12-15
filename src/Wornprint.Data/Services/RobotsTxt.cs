using System.Globalization;

namespace Wornprint.Data.Services;

/// <summary>
/// The rules in a robots.txt that apply to one User-Agent: Allow/Disallow paths (with * and $ wildcards, longest match
/// wins, Allow wins a tie), Crawl-delay and Sitemap lines. Uses the group naming the bot if there is one, else "*".
/// </summary>
public sealed class RobotsTxt
{
    private readonly List<(bool Allow, string Pattern)> _rules;

    private RobotsTxt(List<(bool, string)> rules, double? crawlDelay, List<string> sitemaps)
    {
        _rules = rules;
        CrawlDelaySeconds = crawlDelay;
        Sitemaps = sitemaps;
    }

    public double? CrawlDelaySeconds { get; }
    public IReadOnlyList<string> Sitemaps { get; }

    /// <summary>Everything allowed (used when the site has no robots.txt).</summary>
    public static RobotsTxt AllowAll { get; } = new([], null, []);

    public static RobotsTxt Parse(string text, string userAgent)
    {
        var botToken = userAgent.Split('/', ' ')[0].ToLowerInvariant();
        var groups = new List<Group>();
        var sitemaps = new List<string>();
        Group? current = null;
        var lastWasAgent = false;
        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.Split('#')[0].Trim();
            var colon = line.IndexOf(':');
            if (colon <= 0) continue;
            var key = line[..colon].Trim().ToLowerInvariant();
            var value = line[(colon + 1)..].Trim();
            if (key == "user-agent")
            {
                // Consecutive User-agent lines share one group of rules.
                if (current is null || !lastWasAgent) groups.Add(current = new Group());
                current.Agents.Add(value.ToLowerInvariant());
                lastWasAgent = true;
                continue;
            }
            lastWasAgent = false;
            if (key == "sitemap") sitemaps.Add(value);
            else if (current is null) continue;
            else if (key is "allow" or "disallow" && value.Length > 0) current.Rules.Add((key == "allow", value));
            else if (key == "crawl-delay" && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) current.Delay = d;
        }
        var mine = groups.Where(g => g.Agents.Any(a => a != "*" && botToken.Contains(a))).ToList();
        if (mine.Count == 0) mine = groups.Where(g => g.Agents.Contains("*")).ToList();
        return new RobotsTxt(mine.SelectMany(g => g.Rules).ToList(), mine.Max(g => g.Delay), sitemaps);
    }

    /// <summary>Whether a path (with its query string) may be fetched.</summary>
    public bool IsAllowed(string pathAndQuery)
    {
        var best = -1;
        var allowed = true;
        foreach (var (allow, pattern) in _rules)
        {
            if (!Matches(pattern, pathAndQuery)) continue;
            if (pattern.Length > best || (pattern.Length == best && allow))
            {
                best = pattern.Length;
                allowed = allow;
            }
        }
        return allowed;
    }

    private static bool Matches(string pattern, string path)
    {
        var anchored = pattern.EndsWith('$');
        if (anchored) pattern = pattern[..^1];
        var parts = pattern.Split('*');
        if (!path.StartsWith(parts[0], StringComparison.Ordinal)) return false;
        var at = parts[0].Length;
        for (var i = 1; i < parts.Length; i++)
        {
            var found = path.IndexOf(parts[i], at, StringComparison.Ordinal);
            if (found < 0) return false;
            at = found + parts[i].Length;
        }
        if (!anchored) return true;
        // With $, the pattern must reach the end of the path: the last part must end it (or be empty after a *).
        return parts.Length == 1 ? at == path.Length : parts[^1].Length == 0 || path.EndsWith(parts[^1], StringComparison.Ordinal);
    }

    /// <summary>One User-agent group of a robots.txt.</summary>
    private sealed class Group
    {
        public List<string> Agents { get; } = [];
        public List<(bool Allow, string Pattern)> Rules { get; } = [];
        public double? Delay { get; set; }
    }
}
