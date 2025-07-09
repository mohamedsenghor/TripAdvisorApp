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
    public class Reservation
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdReservation { get; set; }

        [Required(ErrorMessage = "Annonce ID is required.")]
        public int IdAnnonce { get; set; }

        [Required(ErrorMessage = "Guest User ID is required.")]
        public int IdGuestUser { get; set; }

        [Required(ErrorMessage = "Reservation start date is required.")]
        public DateTime DateDebutReservation { get; set; }

        [Required(ErrorMessage = "Reservation end date is required.")]
        public DateTime DateFinReservation { get; set; }

        [Required(ErrorMessage = "Reservation status is required.")]
        public ReservationStatut StatutReservation { get; set; }

        [Required(ErrorMessage = "Total amount is required.")]
        [Column(TypeName = "decimal(18,2)")] // Standard currency precision
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "Total amount must be a positive value.")]
        public decimal MontantTotal { get; set; }

        [Required]
        public DateTime ReservationDate { get; set; } = DateTime.UtcNow;

        [Required(ErrorMessage = "Number of guests is required.")]
        [Range(1, int.MaxValue, ErrorMessage = "Number of guests must be at least 1.")]
        public int NbreGuests { get; set; }

        // --- Navigation Properties ---
        // A Reservation is for one Annonce
        [ForeignKey(nameof(IdAnnonce))]
        public Annonce? Annonce { get; set; }

        // A Reservation is made by one User (Guest)
        [ForeignKey(nameof(IdGuestUser))]
        public User? GuestUser { get; set; }
    }
}
