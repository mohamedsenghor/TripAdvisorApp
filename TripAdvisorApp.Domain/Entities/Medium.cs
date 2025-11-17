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
    public class Medium
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdMedium { get; set; }

        [Required(ErrorMessage = "Property ID is required.")]
        public int IdBien { get; set; }

        [Required(ErrorMessage = "Medium type is required.")]
        public MediumType TypeMedium { get; set; }

        [Required(ErrorMessage = "File extension is required.")]
        [StringLength(10, ErrorMessage = "Extension cannot exceed 10 characters.")]
        public string Extension { get; set; } = string.Empty;

        // ObjectName is the storage key for the uploaded object in MinIO/S3
        [Required(ErrorMessage = "ObjectName is required.")]
        [StringLength(500, ErrorMessage = "ObjectName cannot exceed 500 characters.")]
        public string ObjectName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Medium status is required.")]
        public MediumStatut Statut { get; set; }

        [Required]
        public DateTime UploadDate { get; set; } = DateTime.UtcNow;

        // --- Navigation Properties ---
        // A Medium belongs to one Bien
        [ForeignKey(nameof(IdBien))]
        public Bien? Bien { get; set; }
    }
}
