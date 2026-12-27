using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Veriworn.Tests.Support;

/// <summary>The app's own model, with the two types SQLite can't add up or compare (decimal and DateTimeOffset) stored as numbers.</summary>
public sealed class SqliteModel(ModelCustomizerDependencies dependencies) : RelationalModelCustomizer(dependencies)
{
    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);
        foreach (var p in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetProperties()))
        {
            var type = Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType;
            if (type == typeof(decimal)) p.SetValueConverter(new CastingConverter<decimal, double>());
            else if (type == typeof(DateTimeOffset))
                p.SetValueConverter(new ValueConverter<DateTimeOffset, long>(d => d.UtcTicks, t => new DateTimeOffset(t, TimeSpan.Zero)));
        }
    }
}
