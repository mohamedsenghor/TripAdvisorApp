using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Domain.Entities;
using TripAdvisorApp.Domain.Interfaces;
using TripAdvisorApp.Infrastructure.Data;

namespace TripAdvisorApp.Infrastructure.Repositories
{
    public class ReservationRepository : GenericRepository<Reservation>, IReservationRepository
    {
        public ReservationRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<Reservation>> GetReservationsByGuestIdAsync(int guestUserId)
        {
            return await _dbSet.AsNoTracking()
                               .Where(r => r.IdGuestUser == guestUserId)
                               .ToListAsync();
        }

        public async Task<IEnumerable<Reservation>> GetReservationsByAnnonceIdAsync(int annonceId)
        {
            return await _dbSet.AsNoTracking()
                               .Where(r => r.IdAnnonce == annonceId)
                               .ToListAsync();
        }

        public async Task<IEnumerable<Reservation>> GetReservationsForHostPropertiesAsync(int hostUserId)
        {
            // This query involves joining across entities
            return await _context.Reservations
                                 .AsNoTracking()
                                 .Include(r => r.Annonce) // Include Annonce to access its properties
                                 .ThenInclude(a => a.Bien) // Then include Bien from Annonce
                                 .Where(r => r.Annonce != null && r.Annonce.Bien != null && r.Annonce.Bien.IdOwnerUser == hostUserId)
                                 .ToListAsync();
        }
    }
}
