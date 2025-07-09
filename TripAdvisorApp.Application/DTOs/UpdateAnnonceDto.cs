using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TripAdvisorApp.Application.DTOs
{
    public class UpdateAnnonceDto : CreateAnnonceDto
    {
        [Required(ErrorMessage = "Annonce ID is required for update.")]
        public int IdAnnonce { get; set; }
        // IdBien and IdHostUser are not included as they should not be changeable via update DTO
    }
}
