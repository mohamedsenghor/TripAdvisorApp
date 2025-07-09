using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Application.DTOs
{
    public class ReservationDto
    {
        public int IdReservation { get; set; }
        public int IdAnnonce { get; set; }
        public int IdGuestUser { get; set; }
        public DateTime DateDebutReservation { get; set; }
        public DateTime DateFinReservation { get; set; }
        public ReservationStatut StatutReservation { get; set; }
        public decimal MontantTotal { get; set; }
        public DateTime ReservationDate { get; set; }
        public int NbreGuests { get; set; }
        public AnnonceDto? Annonce { get; set; }
        public UserDto? GuestUser { get; set; }
    }
}
