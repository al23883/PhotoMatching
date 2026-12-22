using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.Audit;

/// <summary>Something done in the web app. The step is only for <see cref="ShirtActivity.StepOpened"/>.</summary>
public sealed record ApiShirtActivityRequest(ShirtActivity Activity, SetupStep? Step = null);
