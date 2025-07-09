using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TripAdvisorApp.Application.DTOs
{
    public class UpdateBienDto : CreateBienDto
    {
        [Required(ErrorMessage = "Bien ID is required for update.")]
        public int IdBien { get; set; }
    }
}
