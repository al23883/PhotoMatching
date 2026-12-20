using System.Text.Json.Serialization;
using Veriworn.Core.Enum;

namespace Veriworn.Core.Models;

public class LookupValue
{
    public int Id { get; set; }
    public LookupKind Kind { get; set; }
    public string Value { get; set; } = "";
    /// <summary>Primary/secondary kit colours, for clubs (hex). Null for other kinds.</summary>
    public string? Color1 { get; set; }
    public string? Color2 { get; set; }
    public int SortOrder { get; set; }
    /// <summary>For <see cref="LookupKind.ClubCountry"/>: true for a national team, false for a club.</summary>
    public bool IsCountry { get; set; }
    /// <summary>
    /// For clubs and competitions: the country they belong to, which is a <see cref="LookupKind.ClubCountry"/> value
    /// with <see cref="IsCountry"/> set. Null when unknown, and always null for countries themselves.
    /// </summary>
    public int? CountryId { get; set; }
    public LookupValue? Country { get; set; }
}
