using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Domain.Entities
{
    public class User
    {
        [Key] // Specifies IdUser as the Primary Key
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)] // Auto-incrementing
        public int IdUser { get; set; }

        [Required(ErrorMessage = "Username is required.")]
        [StringLength(50, ErrorMessage = "Username cannot exceed 50 characters.")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [StringLength(255, ErrorMessage = "Email cannot exceed 255 characters.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password hash is required.")]
        [StringLength(255, ErrorMessage = "Password hash cannot exceed 255 characters.")]
        public string PasswordHash { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password salt is required.")]
        [StringLength(255, ErrorMessage = "Password salt cannot exceed 255 characters.")]
        public string PasswordSalt { get; set; } = string.Empty;

        [Required(ErrorMessage = "First name is required.")]
        [StringLength(100, ErrorMessage = "First name cannot exceed 100 characters.")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(100, ErrorMessage = "Last name cannot exceed 100 characters.")]
        public string LastName { get; set; } = string.Empty;

        [StringLength(20, ErrorMessage = "Phone number cannot exceed 20 characters.")]
        public string? PhoneNumber { get; set; } // Nullable string for optional field

        [Required]
        public DateTime RegistrationDate { get; set; } = DateTime.UtcNow; // Set default to UTC now

        // Email verification
        public bool EmailConfirmed { get; set; } = false;

        public string? EmailVerificationToken { get; set; }

        public DateTime? EmailVerificationTokenExpiresAt { get; set; }

        [Required(ErrorMessage = "User role is required.")]
        public UserRole UserRole { get; set; }

        // --- Navigation Properties ---
        // A User (Host) can own multiple Biens
        public ICollection<Bien>? OwnedBiens { get; set; }

        // A User (Host) can create multiple Annonces
        public ICollection<Annonce>? CreatedAnnonces { get; set; }

        // A User (Guest) can make multiple Reservations
        public ICollection<Reservation>? MadeReservations { get; set; }
    }
}
