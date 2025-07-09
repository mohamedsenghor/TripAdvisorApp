using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Application.DTOs
{
    public class BienDto
    {
        public int IdBien { get; set; }
        public int IdOwnerUser { get; set; } // The ID of the user who owns this property
        public string LibelleBien { get; set; } = string.Empty;
        public string DescriptionBien { get; set; } = string.Empty;
        public string Region { get; set; } = string.Empty;
        public string Pays { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public decimal Latitude { get; set; }
        public decimal Longitude { get; set; }
        public int NbreChambres { get; set; }
        public int NbreLits { get; set; }
        public int NbreSallesEau { get; set; }
        public BienType TypeBien { get; set; }
        public int MaxGuests { get; set; }

        // Optional: Include a list of associated media DTOs
        public ICollection<MediumDto>? Media { get; set; }
    }
}
