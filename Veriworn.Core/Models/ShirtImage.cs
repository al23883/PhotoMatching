using System.Text.Json.Serialization;
using Veriworn.Core.Enum;

namespace Veriworn.Core.Models;

public class ShirtImage
{
    public int Id { get; set; }
    public int ShirtId { get; set; }
    [JsonIgnore] public Shirt? Shirt { get; set; }
    /// <summary>The photo itself (<see cref="StoredFile"/>, kind <see cref="StoredFileKind.ShirtPhoto"/>).</summary>
    public int FileId { get; set; }
    [JsonIgnore] public StoredFile? File { get; set; }
    public string OriginalFileName { get; set; } = "";
    public ShirtView View { get; set; }
    /// <summary>The photo the user picked as the shirt's thumbnail (at most one per shirt).</summary>
    public bool IsDefault { get; set; }
    public string? Notes { get; set; }
    public DateTime UploadedUtc { get; set; } = DateTime.UtcNow;
}
