using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdentityAccess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEndUserProfileKeycloakSubject : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "KeycloakSubject",
                schema: "identity_access",
                table: "EndUserProfiles",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EndUserProfiles_KeycloakSubject",
                schema: "identity_access",
                table: "EndUserProfiles",
                column: "KeycloakSubject",
                unique: true,
                filter: "\"KeycloakSubject\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EndUserProfiles_KeycloakSubject",
                schema: "identity_access",
                table: "EndUserProfiles");

            migrationBuilder.DropColumn(
                name: "KeycloakSubject",
                schema: "identity_access",
                table: "EndUserProfiles");
        }
    }
}
