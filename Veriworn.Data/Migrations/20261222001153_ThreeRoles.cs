using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Veriworn.Data.Migrations
{
    /// <summary>
    /// A company's roles become Company Admin and User (they were Owner, Admin and Member). Roles are stored by name, so only
    /// the stored values change.
    /// </summary>
    public partial class ThreeRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE [CompanyMembers] SET [Role] = N'CompanyAdmin' WHERE [Role] IN (N'Owner', N'Admin');");
            migrationBuilder.Sql("UPDATE [CompanyMembers] SET [Role] = N'User' WHERE [Role] = N'Member';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Who was an Owner and who an Admin isn't kept: every Company Admin goes back to Owner, so no company is left without one.
            migrationBuilder.Sql("UPDATE [CompanyMembers] SET [Role] = N'Owner' WHERE [Role] = N'CompanyAdmin';");
            migrationBuilder.Sql("UPDATE [CompanyMembers] SET [Role] = N'Member' WHERE [Role] = N'User';");
        }
    }
}
