namespace Wornprint.Services.Models.Data;

/// <summary>One page of a list, with the number of matching rows across all pages.</summary>
public sealed record ApiPagedResponse<T>(List<T> Items, int Total, int Page, int PageSize);
