using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Application.DTOs
{
    public class AnnonceDto
    {
        public int IdAnnonce { get; set; }
        public int IdBien { get; set; } // The ID of the property this listing is for
        public int IdHostUser { get; set; } // The ID of the user who created this listing
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime DateDebutAnnonce { get; set; }
        public DateTime DateFinAnnonce { get; set; }
        public decimal DailyPrice { get; set; }
        public AnnonceStatut AnnonceStatut { get; set; }
        public DateTime CreationDate { get; set; }

        // Optional: Include details of the associated Bien if needed for public listings
        public BienDto? Bien { get; set; }
    }
}
