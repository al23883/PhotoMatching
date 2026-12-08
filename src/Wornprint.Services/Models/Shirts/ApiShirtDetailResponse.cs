using Wornprint.Core.Domain;
using Wornprint.Services.Models.Features;
using Wornprint.Services.Models.ShirtImages;

namespace Wornprint.Services.Models.Shirts;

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
