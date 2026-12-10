using Microsoft.EntityFrameworkCore;
using Wornprint.Data;

namespace Wornprint.Tests;

public class MigrationTests
{
    [Fact]
    public void The_migrations_cover_every_model_change()
    {
        // No database is opened: this only compares the model with the last migration's snapshot.
        var options = new DbContextOptionsBuilder<WornprintDbContext>().UseSqlServer("Server=none;Database=none").Options;
        using var db = new WornprintDbContext(options);
        Assert.False(db.Database.HasPendingModelChanges());
    }
}
