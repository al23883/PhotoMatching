using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Veriworn.Tests.Support;

/// <summary>Does something just before a save, as another person might at the same moment.</summary>
public sealed class BeforeSaving(Action meanwhile) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data, InterceptionResult<int> result, CancellationToken ct = default)
    {
        meanwhile();
        return ValueTask.FromResult(result);
    }
}
