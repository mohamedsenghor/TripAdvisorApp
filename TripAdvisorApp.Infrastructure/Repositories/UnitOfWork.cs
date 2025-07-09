using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Domain.Interfaces;
using TripAdvisorApp.Infrastructure.Data;

namespace TripAdvisorApp.Infrastructure.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;

        // Lazy initialization for repositories
        private IUserRepository? _userRepository;
        private IBienRepository? _bienRepository;
        private IAnnonceRepository? _annonceRepository;
        private IMediumRepository? _mediumRepository;
        private IReservationRepository? _reservationRepository;

        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
        }

        public IUserRepository Users => _userRepository ??= new UserRepository(_context);
        public IBienRepository Biens => _bienRepository ??= new BienRepository(_context);
        public IAnnonceRepository Annonces => _annonceRepository ??= new AnnonceRepository(_context);
        public IMediumRepository Media => _mediumRepository ??= new MediumRepository(_context);
        public IReservationRepository Reservations => _reservationRepository ??= new ReservationRepository(_context);

        public async Task<int> CompleteAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public void Dispose()
        {
            _context.Dispose();
            GC.SuppressFinalize(this); // Suppress finalization for better performance
        }
    }
}
