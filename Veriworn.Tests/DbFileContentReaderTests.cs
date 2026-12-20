using Microsoft.Extensions.DependencyInjection;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Storage;

namespace Veriworn.Tests;

/// <summary>Photos for close-ups and AI checks are read through the registered <see cref="IFileStore"/>.</summary>
public class DbFileContentReaderTests
{
    [Fact]
    public void Reads_through_the_file_store_interface()
    {
        using var services = new ServiceCollection().AddScoped<IFileStore>(_ => new FakeFileStore([1, 2, 3])).BuildServiceProvider();
        using var reader = new DbFileContentReader(services.GetRequiredService<IServiceScopeFactory>());
        Assert.Equal([1, 2, 3], reader.Read(1)!);
        Assert.Null(reader.Read(2));
    }
}
