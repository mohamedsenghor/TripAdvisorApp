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
    public class MediumRepository : GenericRepository<Medium>, IMediumRepository
    {
        public MediumRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<Medium>> GetMediaByBienIdAsync(int bienId)
        {
            return await _dbSet.AsNoTracking()
                               .Where(m => m.IdBien == bienId)
                               .ToListAsync();
        }
    }
}
