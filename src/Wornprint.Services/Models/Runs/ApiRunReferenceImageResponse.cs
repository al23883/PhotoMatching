using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.Runs;

public sealed record ApiRunReferenceImageResponse(int Id, ShirtView View, bool IsDefault, string OriginalFileName);
