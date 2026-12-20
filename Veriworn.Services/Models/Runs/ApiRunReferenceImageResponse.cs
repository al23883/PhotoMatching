using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.Runs;

public sealed record ApiRunReferenceImageResponse(int Id, ShirtView View, bool IsDefault, string OriginalFileName);
