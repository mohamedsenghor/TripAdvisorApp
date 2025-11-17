using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TripAdvisorApp.Infrastructure.Migrations
{
    public partial class RenameUrlToObjectName : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Rename column Url -> ObjectName in Media table
            migrationBuilder.RenameColumn(
                name: "Url",
                table: "Media",
                newName: "ObjectName");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Revert column name
            migrationBuilder.RenameColumn(
                name: "ObjectName",
                table: "Media",
                newName: "Url");
        }
    }
}
