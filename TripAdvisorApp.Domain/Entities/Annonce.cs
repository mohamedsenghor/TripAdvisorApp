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
    public class Annonce
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdAnnonce { get; set; }

        [Required(ErrorMessage = "Property ID is required.")]
        public int IdBien { get; set; }

        [Required(ErrorMessage = "Host User ID is required.")]
        public int IdHostUser { get; set; }

        [Required(ErrorMessage = "Annonce title is required.")]
        [StringLength(200, ErrorMessage = "Annonce title cannot exceed 200 characters.")]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Annonce description cannot exceed 1000 characters.")]
        public string? Description { get; set; } // Nullable for optional

        [Required(ErrorMessage = "Start date of annonce is required.")]
        public DateTime DateDebutAnnonce { get; set; }

        [Required(ErrorMessage = "End date of annonce is required.")]
        public DateTime DateFinAnnonce { get; set; }

        [Required(ErrorMessage = "Daily price is required.")]
        [Column(TypeName = "decimal(18,2)")] // Standard currency precision
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "Daily price must be a positive value.")]
        public decimal DailyPrice { get; set; }

        [Required(ErrorMessage = "Annonce status is required.")]
        public AnnonceStatut AnnonceStatut { get; set; }

        [Required]
        public DateTime CreationDate { get; set; } = DateTime.UtcNow;

        // --- Navigation Properties ---
        // An Annonce belongs to one Bien
        [ForeignKey(nameof(IdBien))]
        public Bien? Bien { get; set; }

        // An Annonce is created by one User (Host)
        [ForeignKey(nameof(IdHostUser))]
        public User? HostUser { get; set; }

        // An Annonce can have multiple Reservations
        public ICollection<Reservation>? Reservations { get; set; }
    }
}
