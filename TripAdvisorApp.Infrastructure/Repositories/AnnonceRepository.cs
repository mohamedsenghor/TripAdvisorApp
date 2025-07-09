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
    public class AnnonceRepository : GenericRepository<Annonce>, IAnnonceRepository
    {
        public AnnonceRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<Annonce>> GetAnnoncesByBienIdAsync(int bienId)
        {
            return await _dbSet.AsNoTracking()
                               .Where(a => a.IdBien == bienId)
                               .ToListAsync();
        }

        public async Task<IEnumerable<Annonce>> GetAnnoncesByHostIdAsync(int hostUserId)
        {
            return await _dbSet.AsNoTracking()
                               .Where(a => a.IdHostUser == hostUserId)
                               .ToListAsync();
        }
    }
}
