namespace Wornprint.Services.Models.Data;

/// <summary>A page of shirt-size records, optionally narrowed to one player, team, competition, source or spider run.</summary>
public sealed class ApiSizeQuery : ApiDataQuery
{
    public int? PlayerId { get; set; }
    public int? TeamId { get; set; }
    public int? CompetitionId { get; set; }
    public int? SourceId { get; set; }
    public int? RunId { get; set; }
}
