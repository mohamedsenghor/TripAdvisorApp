using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Domain.Entities;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Infrastructure.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Define your DbSets for each entity, making them accessible for querying
        public DbSet<User> Users { get; set; }
        public DbSet<Annonce> Annonces { get; set; }
        public DbSet<Bien> Biens { get; set; }
        public DbSet<Medium> Media { get; set; }
        public DbSet<Reservation> Reservations { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // --- Entity Configurations and Constraints (Fluent API) ---
            // These configurations supplement or override Data Annotations
            // and are often preferred for complex setups or when you want
            // to keep the entity classes cleaner.

            // User Entity Configuration
            modelBuilder.Entity<User>(entity =>
            {
                // Unique indexes for Username and Email to prevent duplicates
                entity.HasIndex(u => u.Username).IsUnique();
                entity.HasIndex(u => u.Email).IsUnique();

                // Set default value for RegistrationDate to current UTC timestamp in PostgreSQL
                entity.Property(u => u.RegistrationDate).HasDefaultValueSql("NOW()");
            });

            // Bien Entity Configuration
            modelBuilder.Entity<Bien>(entity =>
            {
                // Configure precision and scale for decimal types (Latitude, Longitude)
                // 'numeric' is the standard SQL type for arbitrary precision numbers
                entity.Property(b => b.Latitude).HasColumnType("numeric(10,7)"); // 10 total digits, 7 after decimal point
                entity.Property(b => b.Longitude).HasColumnType("numeric(10,7)"); // Suitable for geographical coordinates
            });

            // Annonce Entity Configuration
            modelBuilder.Entity<Annonce>(entity =>
            {
                // Configure precision and scale for DailyPrice
                entity.Property(a => a.DailyPrice).HasColumnType("numeric(18,2)"); // Standard for currency

                // Set default value for CreationDate to current UTC timestamp in PostgreSQL
                entity.Property(a => a.CreationDate).HasDefaultValueSql("NOW()");
            });

            // Medium Entity Configuration
            modelBuilder.Entity<Medium>(entity =>
            {
                // Set default value for UploadDate to current UTC timestamp in PostgreSQL
                entity.Property(m => m.UploadDate).HasDefaultValueSql("NOW()");
            });

            // Reservation Entity Configuration
            modelBuilder.Entity<Reservation>(entity =>
            {
                // Configure precision and scale for MontantTotal
                entity.Property(r => r.MontantTotal).HasColumnType("numeric(18,2)"); // Standard for currency

                // Set default value for ReservationDate to current UTC timestamp in PostgreSQL
                entity.Property(r => r.ReservationDate).HasDefaultValueSql("NOW()");
            });

            // --- Relationships (Fluent API) ---
            // Explicitly define relationships and cascade delete behaviors.
            // OnDelete(DeleteBehavior.Restrict) is generally safer to prevent accidental data loss.
            // OnDelete(DeleteBehavior.Cascade) is used where child records should be deleted with the parent.

            // User to Bien (One-to-Many: A User (Host) can own many Biens)
            modelBuilder.Entity<Bien>()
                .HasOne(b => b.OwnerUser) // A Bien has one OwnerUser
                .WithMany(u => u.OwnedBiens) // An OwnerUser can have many OwnedBiens
                .HasForeignKey(b => b.IdOwnerUser) // Foreign Key property in Bien
                .IsRequired() // IdOwnerUser is required
                .OnDelete(DeleteBehavior.Restrict); // If a User is deleted, prevent if they own Biens

            // User to Annonce (One-to-Many: A User (Host) can create many Annonces)
            modelBuilder.Entity<Annonce>()
                .HasOne(a => a.HostUser) // An Annonce has one HostUser
                .WithMany(u => u.CreatedAnnonces) // A HostUser can have many CreatedAnnonces
                .HasForeignKey(a => a.IdHostUser) // Foreign Key property in Annonce
                .IsRequired() // IdHostUser is required
                .OnDelete(DeleteBehavior.Restrict); // If a User is deleted, prevent if they created Annonces

            // User to Reservation (One-to-Many: A User (Guest) can make many Reservations)
            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.GuestUser) // A Reservation has one GuestUser
                .WithMany(u => u.MadeReservations) // A GuestUser can have many MadeReservations
                .HasForeignKey(r => r.IdGuestUser) // Foreign Key property in Reservation
                .IsRequired() // IdGuestUser is required
                .OnDelete(DeleteBehavior.Restrict); // If a User is deleted, prevent if they have Reservations

            // Bien to Annonce (One-to-Many: A Bien can have many Annonces)
            modelBuilder.Entity<Annonce>()
                .HasOne(a => a.Bien) // An Annonce belongs to one Bien
                .WithMany(b => b.Annonces) // A Bien can have many Annonces
                .HasForeignKey(a => a.IdBien) // Foreign Key property in Annonce
                .IsRequired() // IdBien is required
                .OnDelete(DeleteBehavior.Cascade); // If a Bien is deleted, its associated Annonces are deleted

            // Bien to Medium (One-to-Many: A Bien can have many Media)
            modelBuilder.Entity<Medium>()
                .HasOne(m => m.Bien) // A Medium belongs to one Bien
                .WithMany(b => b.Media) // A Bien can have many Media
                .HasForeignKey(m => m.IdBien) // Foreign Key property in Medium
                .IsRequired() // IdBien is required
                .OnDelete(DeleteBehavior.Cascade); // If a Bien is deleted, its associated Media are deleted

            // Annonce to Reservation (One-to-Many: An Annonce can have many Reservations)
            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.Annonce) // A Reservation is for one Annonce
                .WithMany(a => a.Reservations) // An Annonce can have many Reservations
                .HasForeignKey(r => r.IdAnnonce) // Foreign Key property in Reservation
                .IsRequired() // IdAnnonce is required
                .OnDelete(DeleteBehavior.Restrict); // If an Annonce is deleted, prevent if it has Reservations

            // --- Seed Data (Optional) ---
            // You can add initial data to your database here. This is useful for development.
            // Example:
            // Replace all DateTime.UtcNow in HasData with static, hardcoded values

            modelBuilder.Entity<User>().HasData(
                new User
                {
                    IdUser = 1,
                    Username = "hostuser",
                    Email = "host@example.com",
                    PasswordHash = "hashedpasswordforhost", // Use real hashes in production!
                    PasswordSalt = "saltforhost",
                    FirstName = "Host",
                    LastName = "User",
                    PhoneNumber = "111-222-3333",
                    RegistrationDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    UserRole = UserRole.Host
                },
                new User
                {
                    IdUser = 2,
                    Username = "guestuser",
                    Email = "guest@example.com",
                    PasswordHash = "hashedpasswordforguest", // Use real hashes in production!
                    PasswordSalt = "saltforguest",
                    FirstName = "Guest",
                    LastName = "User",
                    PhoneNumber = "444-555-6666",
                    RegistrationDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    UserRole = UserRole.Guest
                }
            );

            modelBuilder.Entity<Bien>().HasData(
                new Bien
                {
                    IdBien = 1,
                    IdOwnerUser = 1, // Owned by hostuser
                    LibelleBien = "Cozy Downtown Apartment",
                    DescriptionBien = "A beautiful apartment in the heart of the city.",
                    Region = "Downtown",
                    Pays = "USA",
                    Address = "123 Main St, Anytown",
                    Latitude = 34.05223m,
                    Longitude = -118.24368m,
                    NbreChambres = 1,
                    NbreLits = 1,
                    NbreSallesEau = 1,
                    TypeBien = BienType.Apartment,
                    MaxGuests = 2
                }
            );

            modelBuilder.Entity<Annonce>().HasData(
                new Annonce
                {
                    IdAnnonce = 1,
                    IdBien = 1,
                    IdHostUser = 1, // Created by hostuser
                    Title = "Downtown Apartment - Summer Special",
                    Description = "Available for summer bookings!",
                    DateDebutAnnonce = new DateTime(2025, 7, 15, 0, 0, 0, DateTimeKind.Utc),
                    DateFinAnnonce = new DateTime(2025, 8, 31, 0, 0, 0, DateTimeKind.Utc),
                    DailyPrice = 100.00m,
                    AnnonceStatut = AnnonceStatut.Active,
                    CreationDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                }
            );

            modelBuilder.Entity<Medium>().HasData(
                new Medium
                {
                    IdMedium = 1,
                    IdBien = 1,
                    TypeMedium = MediumType.Image,
                    Extension = "jpg",
                    Url = "https://placehold.co/600x400/000000/FFFFFF?text=Apartment+Image+1",
                    Statut = MediumStatut.Active,
                    UploadDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                }
            );

            modelBuilder.Entity<Reservation>().HasData(
                new Reservation
                {
                    IdReservation = 1,
                    IdAnnonce = 1,
                    IdGuestUser = 2, // Made by guestuser
                    DateDebutReservation = new DateTime(2025, 7, 20, 0, 0, 0, DateTimeKind.Utc),
                    DateFinReservation = new DateTime(2025, 7, 25, 0, 0, 0, DateTimeKind.Utc),
                    StatutReservation = ReservationStatut.Confirmed,
                    MontantTotal = 500.00m, // 5 days * 100 per day
                    ReservationDate = new DateTime(2025, 7, 14, 0, 0, 0, DateTimeKind.Utc),
                    NbreGuests = 2
                }
            );
        }
    }
}
