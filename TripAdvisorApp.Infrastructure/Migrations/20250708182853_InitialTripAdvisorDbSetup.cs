using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TripAdvisorApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialTripAdvisorDbSetup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    IdUser = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Username = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    PasswordHash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    PasswordSalt = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    FirstName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PhoneNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    RegistrationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UserRole = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.IdUser);
                });

            migrationBuilder.CreateTable(
                name: "Biens",
                columns: table => new
                {
                    IdBien = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdOwnerUser = table.Column<int>(type: "integer", nullable: false),
                    LibelleBien = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    DescriptionBien = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Region = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Pays = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Address = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Latitude = table.Column<decimal>(type: "numeric(10,7)", nullable: false),
                    Longitude = table.Column<decimal>(type: "numeric(10,7)", nullable: false),
                    NbreChambres = table.Column<int>(type: "integer", nullable: false),
                    NbreLits = table.Column<int>(type: "integer", nullable: false),
                    NbreSallesEau = table.Column<int>(type: "integer", nullable: false),
                    TypeBien = table.Column<int>(type: "integer", nullable: false),
                    MaxGuests = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Biens", x => x.IdBien);
                    table.ForeignKey(
                        name: "FK_Biens_Users_IdOwnerUser",
                        column: x => x.IdOwnerUser,
                        principalTable: "Users",
                        principalColumn: "IdUser",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Annonces",
                columns: table => new
                {
                    IdAnnonce = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdBien = table.Column<int>(type: "integer", nullable: false),
                    IdHostUser = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    DateDebutAnnonce = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DateFinAnnonce = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DailyPrice = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    AnnonceStatut = table.Column<int>(type: "integer", nullable: false),
                    CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Annonces", x => x.IdAnnonce);
                    table.ForeignKey(
                        name: "FK_Annonces_Biens_IdBien",
                        column: x => x.IdBien,
                        principalTable: "Biens",
                        principalColumn: "IdBien",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Annonces_Users_IdHostUser",
                        column: x => x.IdHostUser,
                        principalTable: "Users",
                        principalColumn: "IdUser",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Media",
                columns: table => new
                {
                    IdMedium = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdBien = table.Column<int>(type: "integer", nullable: false),
                    TypeMedium = table.Column<int>(type: "integer", nullable: false),
                    Extension = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Statut = table.Column<int>(type: "integer", nullable: false),
                    UploadDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Media", x => x.IdMedium);
                    table.ForeignKey(
                        name: "FK_Media_Biens_IdBien",
                        column: x => x.IdBien,
                        principalTable: "Biens",
                        principalColumn: "IdBien",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Reservations",
                columns: table => new
                {
                    IdReservation = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAnnonce = table.Column<int>(type: "integer", nullable: false),
                    IdGuestUser = table.Column<int>(type: "integer", nullable: false),
                    DateDebutReservation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DateFinReservation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StatutReservation = table.Column<int>(type: "integer", nullable: false),
                    MontantTotal = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    ReservationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    NbreGuests = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reservations", x => x.IdReservation);
                    table.ForeignKey(
                        name: "FK_Reservations_Annonces_IdAnnonce",
                        column: x => x.IdAnnonce,
                        principalTable: "Annonces",
                        principalColumn: "IdAnnonce",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reservations_Users_IdGuestUser",
                        column: x => x.IdGuestUser,
                        principalTable: "Users",
                        principalColumn: "IdUser",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "IdUser", "Email", "FirstName", "LastName", "PasswordHash", "PasswordSalt", "PhoneNumber", "RegistrationDate", "UserRole", "Username" },
                values: new object[,]
                {
                    { 1, "host@example.com", "Host", "User", "hashedpasswordforhost", "saltforhost", "111-222-3333", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 2, "hostuser" },
                    { 2, "guest@example.com", "Guest", "User", "hashedpasswordforguest", "saltforguest", "444-555-6666", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1, "guestuser" }
                });

            migrationBuilder.InsertData(
                table: "Biens",
                columns: new[] { "IdBien", "Address", "DescriptionBien", "IdOwnerUser", "Latitude", "LibelleBien", "Longitude", "MaxGuests", "NbreChambres", "NbreLits", "NbreSallesEau", "Pays", "Region", "TypeBien" },
                values: new object[] { 1, "123 Main St, Anytown", "A beautiful apartment in the heart of the city.", 1, 34.05223m, "Cozy Downtown Apartment", -118.24368m, 2, 1, 1, 1, "USA", "Downtown", 1 });

            migrationBuilder.InsertData(
                table: "Annonces",
                columns: new[] { "IdAnnonce", "AnnonceStatut", "CreationDate", "DailyPrice", "DateDebutAnnonce", "DateFinAnnonce", "Description", "IdBien", "IdHostUser", "Title" },
                values: new object[] { 1, 2, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 100.00m, new DateTime(2025, 7, 15, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 8, 31, 0, 0, 0, 0, DateTimeKind.Utc), "Available for summer bookings!", 1, 1, "Downtown Apartment - Summer Special" });

            migrationBuilder.InsertData(
                table: "Media",
                columns: new[] { "IdMedium", "Extension", "IdBien", "Statut", "TypeMedium", "UploadDate", "Url" },
                values: new object[] { 1, "jpg", 1, 1, 1, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "https://placehold.co/600x400/000000/FFFFFF?text=Apartment+Image+1" });

            migrationBuilder.InsertData(
                table: "Reservations",
                columns: new[] { "IdReservation", "DateDebutReservation", "DateFinReservation", "IdAnnonce", "IdGuestUser", "MontantTotal", "NbreGuests", "ReservationDate", "StatutReservation" },
                values: new object[] { 1, new DateTime(2025, 7, 20, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 7, 25, 0, 0, 0, 0, DateTimeKind.Utc), 1, 2, 500.00m, 2, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 2 });

            migrationBuilder.CreateIndex(
                name: "IX_Annonces_IdBien",
                table: "Annonces",
                column: "IdBien");

            migrationBuilder.CreateIndex(
                name: "IX_Annonces_IdHostUser",
                table: "Annonces",
                column: "IdHostUser");

            migrationBuilder.CreateIndex(
                name: "IX_Biens_IdOwnerUser",
                table: "Biens",
                column: "IdOwnerUser");

            migrationBuilder.CreateIndex(
                name: "IX_Media_IdBien",
                table: "Media",
                column: "IdBien");

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_IdAnnonce",
                table: "Reservations",
                column: "IdAnnonce");

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_IdGuestUser",
                table: "Reservations",
                column: "IdGuestUser");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_Username",
                table: "Users",
                column: "Username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Media");

            migrationBuilder.DropTable(
                name: "Reservations");

            migrationBuilder.DropTable(
                name: "Annonces");

            migrationBuilder.DropTable(
                name: "Biens");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
