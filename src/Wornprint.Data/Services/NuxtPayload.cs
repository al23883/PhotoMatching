using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Wornprint.Data.Services;

/// <summary>
/// Decodes the page data a Nuxt site embeds in its HTML (&lt;script id="__NUXT_DATA__"&gt;). It is a flat JSON array in
/// "devalue" form: objects and arrays hold the indexes of their values, and wrappers such as ["Reactive", i] mark Vue state.
/// </summary>
public static partial class NuxtPayload
{
    private static readonly HashSet<string> Wrappers = ["Reactive", "ShallowReactive", "Ref", "ShallowRef", "EmptyRef", "EmptyShallowRef", "NuxtError"];

    [GeneratedRegex("""<script[^>]*id="__NUXT_DATA__"[^>]*>(.*?)</script>""", RegexOptions.Singleline)]
    private static partial Regex ScriptTag();

    /// <summary>The decoded page data, or null when the page has none.</summary>
    public static JsonNode? FromHtml(string html)
    {
        var m = ScriptTag().Match(html);
        if (!m.Success) return null;
        if (JsonNode.Parse(m.Groups[1].Value) is not JsonArray flat || flat.Count == 0) return null;
        var memo = new Dictionary<int, JsonNode?>();
        var busy = new HashSet<int>();
        return Decode(flat, 0, memo, busy);
    }

    private static JsonNode? Decode(JsonArray flat, int index, Dictionary<int, JsonNode?> memo, HashSet<int> busy)
    {
        if (index < 0 || index >= flat.Count) return null;
        if (memo.TryGetValue(index, out var done)) return done?.DeepClone();
        if (!busy.Add(index)) return null; // a cycle: leave it out
        var raw = flat[index];
        JsonNode? result;
        switch (raw)
        {
            case JsonArray arr when arr.Count > 0 && arr[0] is JsonValue v && v.TryGetValue<string>(out var tag) && (Wrappers.Contains(tag) || tag is "Date" or "Set" or "Map"):
                result = tag switch
                {
                    "Date" => arr.Count > 1 ? arr[1]?.DeepClone() : null,
                    "Set" or "Map" => new JsonArray(arr.Skip(1).Select(x => Decode(flat, Index(x), memo, busy)).ToArray()),
                    _ => arr.Count > 1 ? Decode(flat, Index(arr[1]), memo, busy) : null,
                };
                break;
            case JsonArray arr:
                result = new JsonArray(arr.Select(x => Decode(flat, Index(x), memo, busy)).ToArray());
                break;
            case JsonObject obj:
                var o = new JsonObject();
                foreach (var (key, value) in obj) o[key] = Decode(flat, Index(value), memo, busy);
                result = o;
                break;
            default:
                result = raw?.DeepClone();
                break;
        }
        busy.Remove(index);
        memo[index] = result;
        return result?.DeepClone();
    }

    private static int Index(JsonNode? node) => node is JsonValue v && v.TryGetValue<int>(out var i) ? i : -1;

    /// <summary>The first object (depth first) for which <paramref name="match"/> is true.</summary>
    public static JsonObject? Find(JsonNode? node, Func<JsonObject, bool> match, int depth = 0)
    {
        if (node is null || depth > 40) return null;
        if (node is JsonObject obj)
        {
            if (match(obj)) return obj;
            foreach (var (_, child) in obj)
                if (Find(child, match, depth + 1) is { } found) return found;
        }
        else if (node is JsonArray arr)
        {
            foreach (var child in arr)
                if (Find(child, match, depth + 1) is { } found) return found;
        }
        return null;
    }
}
