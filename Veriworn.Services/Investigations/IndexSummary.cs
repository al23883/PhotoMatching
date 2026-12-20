using Microsoft.EntityFrameworkCore;

namespace Veriworn.Services.Investigations;

public sealed record IndexSummary(int Total, int Added, int Updated, int Missing);
