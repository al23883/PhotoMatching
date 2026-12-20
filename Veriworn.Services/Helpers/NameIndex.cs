using Veriworn.Core.Helpers;

namespace Veriworn.Services.Helpers;

/// <summary>
/// One kind of reference value for <see cref="ReferenceMatcher"/>, indexed by name, by alias and by loose key.
/// The first value added wins a tie.
/// </summary>
internal sealed class NameIndex<T> where T : class
{
    private readonly Dictionary<string, List<T>> _names = [];
    private readonly Dictionary<string, List<T>> _aliases = [];
    private readonly Dictionary<string, List<T>> _loose = [];

    public void Add(T value, string name, IEnumerable<string> aliases)
    {
        Put(_names, NameKey.Normalize(name), value);
        Put(_loose, NameKey.Loose(name), value);
        foreach (var alias in aliases)
        {
            Put(_aliases, NameKey.Normalize(alias), value);
            Put(_loose, NameKey.Loose(alias), value);
        }
    }

    public T? Find(string? name, Func<T, bool>? fits = null)
    {
        var key = NameKey.Normalize(name);
        if (key.Length == 0) return null;
        fits ??= _ => true;
        if (First(_names, key, fits) is { } byName) return byName;
        if (First(_aliases, key, fits) is { } byAlias) return byAlias;
        var loose = NameKey.Loose(name);
        if (loose.Length == 0 || !_loose.TryGetValue(loose, out var candidates)) return null;
        var distinct = candidates.Where(fits).Distinct().Take(2).ToList();
        return distinct.Count == 1 ? distinct[0] : null;
    }

    private static T? First(Dictionary<string, List<T>> index, string key, Func<T, bool> fits) =>
        index.TryGetValue(key, out var list) ? list.FirstOrDefault(fits) : null;

    private static void Put(Dictionary<string, List<T>> index, string key, T value)
    {
        if (key.Length == 0) return;
        if (!index.TryGetValue(key, out var list)) index[key] = list = [];
        if (!list.Contains(value)) list.Add(value);
    }
}
