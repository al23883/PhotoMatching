using Microsoft.EntityFrameworkCore;
using Veriworn.Data;

namespace Veriworn.Tests;

public class MigrationTests
{
    [Fact]
    public void The_migrations_cover_every_model_change()
    {
        // No database is opened: this only compares the model with the last migration's snapshot.
        var options = new DbContextOptionsBuilder<VeriwornDbContext>().UseSqlServer("Server=none;Database=none").Options;
        using var db = new VeriwornDbContext(options);
        Assert.False(db.Database.HasPendingModelChanges());
    }
}
