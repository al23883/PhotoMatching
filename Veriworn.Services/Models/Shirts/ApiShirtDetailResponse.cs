using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Models.Features;
using Veriworn.Services.Models.ShirtImages;

namespace Veriworn.Services.Models.Shirts;

/// <summary>A shirt with its reference photos and (non-archived) features. PhotosChanged: photos were added or removed since it was last analysed. NotesChanged: what the AI should look for was changed since then.</summary>
public sealed record ApiShirtDetailResponse(
    int Id,
    string Title,
    string? Club,
    string? Season,
    string? KitType,
    string? Manufacturer,
    string? PlayerName,
    string? SquadNumber,
    string? NameOnBack,
    string? Notes,
    FingerprintStatus FingerprintStatus,
    DateTime? FingerprintUtc,
    string? FingerprintSummary,
    string? FingerprintError,
    string? ObservedKit,
    List<ApiShirtImageResponse> Images,
    List<ApiFeatureResponse> Features,
    string? SleeveLength = null,
    bool IsCountry = false,
    bool PhotosChanged = false,
    bool NotesChanged = false,
    ApiShirtCustomer? Customer = null)
{
    /// <summary>The latest issued report: its headline ("10★ Iconic") and reference. Null until one is issued.</summary>
    public string? IssuedHeadline { get; init; }
    public string? IssuedReference { get; init; }
}
