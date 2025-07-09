using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TripAdvisorApp.Domain.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IUserRepository Users { get; }
        IBienRepository Biens { get; }
        IAnnonceRepository Annonces { get; }
        IMediumRepository Media { get; }
        IReservationRepository Reservations { get; }

        Task<int> CompleteAsync(); // Saves all changes in the unit of work.
    }
}
