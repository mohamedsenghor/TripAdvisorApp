using System.ComponentModel.DataAnnotations;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Application.DTOs
{
    public class CreateUploadRequestDto
    {
        [Required]
        public int IdBien { get; set; }

        [Required]
        public MediumType TypeMedium { get; set; }

        [Required]
        [StringLength(10)]
        public string Extension { get; set; } = string.Empty;

        // Optional content type to restrict upload
        public string? ContentType { get; set; }
    }
}
