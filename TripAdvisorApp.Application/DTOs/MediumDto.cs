using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Application.DTOs
{
    public class MediumDto
    {
        public int IdMedium { get; set; }
        public int IdBien { get; set; }
        public MediumType TypeMedium { get; set; }
        public string Extension { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public MediumStatut Statut { get; set; }
        public DateTime UploadDate { get; set; }
    }
}
