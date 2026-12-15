namespace Wornprint.Core.Domain;

/// <summary>Where shirt-size records came from: a site the spider reads, such as mws.com.</summary>
public class DataSource
{
    public int SourceId { get; set; }
    public string Name { get; set; } = "";
    public string? BaseUrl { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
