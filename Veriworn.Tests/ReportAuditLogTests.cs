using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Models;
using Veriworn.Data;

namespace Veriworn.Tests;

public class ReportAuditLogTests
{
    [Fact]
    public void The_audit_log_is_linked_to_nothing_so_deleting_a_shirt_cannot_remove_it()
    {
        using var db = new VeriwornDbContext(new DbContextOptionsBuilder<VeriwornDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var log = db.Model.FindEntityType(typeof(ReportAuditLog))!;
        Assert.Empty(log.GetForeignKeys());
        Assert.Empty(log.GetReferencingForeignKeys());
    }
}
