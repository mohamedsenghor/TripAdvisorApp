using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Domain.Entities;

namespace TripAdvisorApp.Domain.Interfaces
{
    public interface IReservationRepository : IGenericRepository<Reservation>
    {
        Task<IEnumerable<Reservation>> GetReservationsByGuestIdAsync(int guestUserId);
        Task<IEnumerable<Reservation>> GetReservationsByAnnonceIdAsync(int annonceId);
        Task<IEnumerable<Reservation>> GetReservationsForHostPropertiesAsync(int hostUserId);
        // Add methods for filtering reservations (e.g., by date, status) here.
    }
}
