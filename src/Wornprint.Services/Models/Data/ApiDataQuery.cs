namespace Wornprint.Services.Models.Data;

/// <summary>A page of a searchable admin data list (bound from the query string).</summary>
public class ApiDataQuery
{
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
    /// <summary>A column name from the list; unknown names fall back to the list's default order.</summary>
    public string? SortBy { get; set; }
    public bool Descending { get; set; }
}
