using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Application.DTOs;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Application.Services
{
    public interface IUserService
    {
        // User Registration
        Task<UserDto> RegisterUserAsync(CreateUserDto createUserDto);

        // Admin User Registration
        Task<UserDto> RegisterAdminUserAsync(CreateAdminUserDto createAdminUserDto);

        // User Authentication (Login)
        Task<AuthResponseDto?> LoginAsync(LoginDto loginDto);

        // User Profile Retrieval
        Task<UserDto?> GetUserByIdAsync(int id);
        Task<UserDto?> GetUserByUsernameAsync(string username);
        Task<IEnumerable<UserDto>> GetAllUsersAsync(); // Admin-only or restricted access

        // User Profile Update
        Task UpdateUserAsync(UpdateUserDto updateUserDto);

        // User Deletion (consider soft delete in real applications)
        Task DeleteUserAsync(int id);

        // Additional utility methods for authorization checks (optional, can be done via claims)
        Task<bool> IsUserInRoleAsync(int userId, UserRole role);

        // Email verification
        Task<bool> VerifyEmailAsync(string token);
        Task<bool> ResendVerificationEmailAsync(string email);
    }
}
