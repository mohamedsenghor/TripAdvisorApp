using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Domain.Entities;

namespace TripAdvisorApp.Domain.Interfaces
{
    public interface IBienRepository : IGenericRepository<Bien>
    {
        Task<IEnumerable<Bien>> GetBiensByOwnerAsync(int ownerUserId);
        // Add methods for searching/filtering properties (e.g., by region, type) here.
    }
}
