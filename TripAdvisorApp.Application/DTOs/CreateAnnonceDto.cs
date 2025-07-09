using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Application.DTOs
{
    public class CreateAnnonceDto
    {
        [Required(ErrorMessage = "Property ID is required for the listing.")]
        public int IdBien { get; set; } // The property this listing is for
        // IdHostUser will be derived from the authenticated user's token, not provided by client

        [Required(ErrorMessage = "Annonce title is required.")]
        [StringLength(200, ErrorMessage = "Annonce title cannot exceed 200 characters.")]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Annonce description cannot exceed 1000 characters.")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Start date of annonce is required.")]
        public DateTime DateDebutAnnonce { get; set; }

        [Required(ErrorMessage = "End date of annonce is required.")]
        public DateTime DateFinAnnonce { get; set; }

        [Required(ErrorMessage = "Daily price is required.")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "Daily price must be a positive value.")]
        public decimal DailyPrice { get; set; }

        // AnnonceStatut will be set by the system (e.g., Draft or Active by default)
        // Client might propose a status, but service should validate/override.
        public AnnonceStatut AnnonceStatut { get; set; } = AnnonceStatut.Draft;
    }
}
