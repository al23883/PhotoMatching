using System.Text;

namespace Wornprint.Data.Services;

/// <summary>The lines a spider run writes (time-stamped), capped so a long run can't make a huge log.</summary>
public sealed class RunLog
{
    private const int MaxLines = 1000;
    private readonly List<string> _lines = [];
    private int _dropped;

    public event Action<string>? Written;

    public void Add(string line)
    {
        var stamped = $"{DateTime.Now:HH:mm:ss} {line}";
        Written?.Invoke(stamped);
        if (_lines.Count < MaxLines) _lines.Add(stamped);
        else _dropped++;
    }

    public override string ToString()
    {
        var sb = new StringBuilder();
        foreach (var l in _lines) sb.AppendLine(l);
        if (_dropped > 0) sb.AppendLine($"... and {_dropped} more lines not kept.");
        return sb.ToString();
    }
}
