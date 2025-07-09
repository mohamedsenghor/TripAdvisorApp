using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Domain.Entities;

namespace TripAdvisorApp.Domain.Interfaces
{
    public interface IAnnonceRepository : IGenericRepository<Annonce>
    {
        Task<IEnumerable<Annonce>> GetAnnoncesByBienIdAsync(int bienId);
        Task<IEnumerable<Annonce>> GetAnnoncesByHostIdAsync(int hostUserId);
        // Add methods for searching/filtering annonces (e.g., by date range, status) here.
    }
}
