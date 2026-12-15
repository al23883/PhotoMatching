using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Core.Sources;
using Wornprint.Core.Vision;

namespace Wornprint.Data.Services;

public sealed record IndexSummary(int Total, int Added, int Updated, int Missing);
