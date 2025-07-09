using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Application.DTOs
{
    public class CreateBienDto
    {
        // IdOwnerUser will be derived from the authenticated user's token, not provided by client
        [Required(ErrorMessage = "Property label is required.")]
        [StringLength(200, ErrorMessage = "Property label cannot exceed 200 characters.")]
        public string LibelleBien { get; set; } = string.Empty;

        [Required(ErrorMessage = "Property description is required.")]
        [StringLength(2000, ErrorMessage = "Property description cannot exceed 2000 characters.")]
        public string DescriptionBien { get; set; } = string.Empty;

        [Required(ErrorMessage = "Region is required.")]
        [StringLength(100, ErrorMessage = "Region cannot exceed 100 characters.")]
        public string Region { get; set; } = string.Empty;

        [Required(ErrorMessage = "Country is required.")]
        [StringLength(100, ErrorMessage = "Country cannot exceed 100 characters.")]
        public string Pays { get; set; } = string.Empty;

        [Required(ErrorMessage = "Address is required.")]
        [StringLength(255, ErrorMessage = "Address cannot exceed 255 characters.")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "Latitude is required.")]
        [Range(-90.0, 90.0, ErrorMessage = "Latitude must be between -90 and 90.")]
        public decimal Latitude { get; set; }

        [Required(ErrorMessage = "Longitude is required.")]
        [Range(-180.0, 180.0, ErrorMessage = "Longitude must be between -180 and 180.")]
        public decimal Longitude { get; set; }

        [Required(ErrorMessage = "Number of bedrooms is required.")]
        [Range(0, int.MaxValue, ErrorMessage = "Number of bedrooms must be a non-negative integer.")]
        public int NbreChambres { get; set; }

        [Required(ErrorMessage = "Number of beds is required.")]
        [Range(0, int.MaxValue, ErrorMessage = "Number of beds must be a non-negative integer.")]
        public int NbreLits { get; set; }

        [Required(ErrorMessage = "Number of bathrooms is required.")]
        [Range(0, int.MaxValue, ErrorMessage = "Number of bathrooms must be a non-negative integer.")]
        public int NbreSallesEau { get; set; }

        [Required(ErrorMessage = "Property type is required.")]
        public BienType TypeBien { get; set; }

        [Required(ErrorMessage = "Maximum number of guests is required.")]
        [Range(1, int.MaxValue, ErrorMessage = "Maximum guests must be at least 1.")]
        public int MaxGuests { get; set; }
    }
}
