using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Application.DTOs
{
    public class CreateMediumDto
    {
        [Required(ErrorMessage = "Property ID is required for the medium.")]
        public int IdBien { get; set; }

        [Required(ErrorMessage = "Medium type is required.")]
        public MediumType TypeMedium { get; set; }

        [Required(ErrorMessage = "File extension is required.")]
        [StringLength(10, ErrorMessage = "Extension cannot exceed 10 characters.")]
        public string Extension { get; set; } = string.Empty;

        [Required(ErrorMessage = "URL is required.")]
        [StringLength(500, ErrorMessage = "URL cannot exceed 500 characters.")]
        [Url(ErrorMessage = "Invalid URL format.")]
        public string Url { get; set; } = string.Empty;

        // Status might be set by the system (e.g., PendingReview)
        public MediumStatut Statut { get; set; } = MediumStatut.PendingReview;
    }
}
