namespace Veriworn.Services.Models.Audit;

/// <summary>A page someone opened: its address, e.g. "/iconic-football-shirts/shirts/12/overview", and what the app calls it.</summary>
public sealed record ApiPageViewRequest(string? Path, string? Page);
