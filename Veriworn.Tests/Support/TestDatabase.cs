using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Veriworn.Data;

namespace Veriworn.Tests.Support;

/// <summary>A real (SQLite) database that lives in memory for one test, so bulk updates, SQL and foreign keys behave as they do for real.</summary>
public sealed class TestDatabase : IDisposable
{
    private readonly string name = $"DataSource=file:{Guid.NewGuid():N}?mode=memory&cache=shared";
    private readonly SqliteConnection keepAlive;

    public TestDatabase()
    {
        keepAlive = new SqliteConnection(name);
        keepAlive.Open();
        using var db = Open();
        db.Database.EnsureCreated();
        // Up to date, as the live database is: every migration is down as done.
        var history = db.GetService<IHistoryRepository>();
        db.Database.ExecuteSqlRaw(history.GetCreateIfNotExistsScript());
        foreach (var m in db.Database.GetMigrations()) db.Database.ExecuteSqlRaw(history.GetInsertScript(new HistoryRow(m, "10")));
    }

    public void Configure(DbContextOptionsBuilder o) => o.UseSqlite(name)
        .ReplaceService<IModelCustomizer, SqliteModel>().ReplaceService<IMigrator, NoMigrations>();

    /// <summary>Another connection to the same data, as each request has.</summary>
    public VeriwornDbContext Open()
    {
        var o = new DbContextOptionsBuilder<VeriwornDbContext>();
        Configure(o);
        return new VeriwornDbContext(o.Options);
    }

    public void Dispose() => keepAlive.Dispose();
}
