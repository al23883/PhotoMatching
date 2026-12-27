using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Veriworn.Tests.Support;

/// <summary>
/// The migrations are written for SQL Server, so a test database is made from the model instead: "migrating" it creates the
/// tables that aren't there yet.
/// </summary>
public sealed class NoMigrations(ICurrentDbContext current) : IMigrator
{
    public void Migrate(string? targetMigration = null) => current.Context.Database.EnsureCreated();
    public Task MigrateAsync(string? targetMigration = null, CancellationToken cancellationToken = default) => current.Context.Database.EnsureCreatedAsync(cancellationToken);
    public string GenerateScript(string? fromMigration = null, string? toMigration = null, MigrationsSqlGenerationOptions options = MigrationsSqlGenerationOptions.Default) => "";
    public bool HasPendingModelChanges() => false;
}
