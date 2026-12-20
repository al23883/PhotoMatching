using Veriworn.Core.Helpers;

namespace Veriworn.Tests;

public class CompanySlugTests
{
    [Theory]
    [InlineData("Iconic Football Shirts", "iconic-football-shirts")]
    [InlineData("  Müller & Söhne Ltd. ", "muller-sohne-ltd")]
    [InlineData("Alex's Shirts", "alexs-shirts")]
    [InlineData("Admin", "admin-shirts")]   // the site's own address
    [InlineData("A", "a-shirts")]
    [InlineData("日本", "new-company")]   // nothing usable in the name
    public void A_name_becomes_a_web_address(string name, string slug)
    {
        Assert.Equal(slug, CompanySlug.From(name));
        Assert.Null(CompanySlug.Problem(CompanySlug.From(name)));
    }

    [Theory]
    [InlineData("iconic", true)]
    [InlineData("iconic-2", true)]
    [InlineData("i", false)]
    [InlineData("Iconic", false)]
    [InlineData("iconic shirts", false)]
    [InlineData("iconic/admin", false)]
    [InlineData("-iconic", false)]
    [InlineData("iconic--shirts", false)]
    [InlineData("login", false)]
    [InlineData("api", false)]
    public void Only_safe_and_free_words_can_be_chosen(string slug, bool ok) => Assert.Equal(ok, CompanySlug.Problem(slug) is null);

    [Fact]
    public void A_long_name_is_cut_to_fit_with_room_for_a_number()
    {
        var slug = CompanySlug.From(new string('a', 200));
        Assert.Equal(CompanySlug.MaxLength, slug.Length);
        Assert.Equal(CompanySlug.MaxLength, CompanySlug.Numbered(slug, 12).Length);
    }
}
