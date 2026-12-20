using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Models.Features;
using Veriworn.Services.Models.ShirtImages;

namespace Veriworn.Services.Models.Shirts;

/// <summary>A shirt with its reference photos and (non-archived) features.</summary>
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
    string[] MatchOn,
    FingerprintStatus FingerprintStatus,
    DateTime? FingerprintUtc,
    string? FingerprintSummary,
    string? FingerprintError,
    string? ObservedKit,
    List<ApiShirtImageResponse> Images,
    List<ApiFeatureResponse> Features,
    string? SleeveLength = null,
    bool IsCountry = false);
