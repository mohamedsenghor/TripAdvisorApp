using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Application.DTOs
{
    public class UpdateReservationStatusDto
    {
        [Required(ErrorMessage = "Reservation ID is required for update.")]
        public int IdReservation { get; set; }

        [Required(ErrorMessage = "New reservation status is required.")]
        public ReservationStatut NewStatut { get; set; }
    }
}
