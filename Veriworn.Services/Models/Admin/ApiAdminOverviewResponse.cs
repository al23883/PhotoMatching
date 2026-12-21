namespace Veriworn.Services.Models.Admin;

/// <summary>Site-wide counts for the admin dashboard.</summary>
public sealed record ApiAdminOverviewResponse(
    int Users,
    int Companies,
    int Admins,
    int Shirts,
    int ShirtPhotos,
    int Libraries,
    int SourcePhotos,
    int Runs,
    Dictionary<string, int> RunsByStatus,
    long InputTokens,
    long OutputTokens,
    Dictionary<string, int> LookupsByKind,
    int IssuedReports);
