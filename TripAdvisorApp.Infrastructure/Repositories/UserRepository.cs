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
    public class UserRepository : GenericRepository<User>, IUserRepository
    {
        public UserRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<User?> GetByUsernameAsync(string username)
        {
            return await _dbSet.AsNoTracking().FirstOrDefaultAsync(u => u.Username == username);
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            return await _dbSet.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<User?> GetByEmailVerificationTokenAsync(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return null;
            return await _dbSet.FirstOrDefaultAsync(u => u.EmailVerificationToken == token);
        }
    }
}
