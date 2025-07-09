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
    public class BienRepository : GenericRepository<Bien>, IBienRepository
    {
        public BienRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<Bien>> GetBiensByOwnerAsync(int ownerUserId)
        {
            return await _dbSet.AsNoTracking()
                               .Where(b => b.IdOwnerUser == ownerUserId)
                               .ToListAsync();
        }
    }
}
