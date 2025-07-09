using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Domain.Entities;

namespace TripAdvisorApp.Domain.Interfaces
{
    public interface IMediumRepository : IGenericRepository<Medium>
    {
        Task<IEnumerable<Medium>> GetMediaByBienIdAsync(int bienId);
        // Add methods for specific media queries if needed.
    }
}
