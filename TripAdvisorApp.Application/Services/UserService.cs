using AutoMapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using TripAdvisorApp.Application.DTOs;
using TripAdvisorApp.Domain.Entities;
using TripAdvisorApp.Domain.Enums;
using TripAdvisorApp.Domain.Interfaces;

namespace TripAdvisorApp.Application.Services
{
    public class UserService : IUserService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IConfiguration _configuration;
        private readonly ILogger<UserService> _logger;

        private readonly IEmailQueue? _emailQueue;

        public UserService(IUnitOfWork unitOfWork, IMapper mapper, IConfiguration configuration, ILogger<UserService> logger, IEmailQueue? emailQueue = null)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _configuration = configuration;
            _logger = logger;
            _emailQueue = emailQueue;
        }

        public async Task<UserDto> RegisterUserAsync(CreateUserDto createUserDto)
        {
            _logger.LogInformation("Registering new user with username: {Username}", createUserDto.Username);
            // 1. Validate input
            if (string.IsNullOrWhiteSpace(createUserDto.Username) ||
                string.IsNullOrWhiteSpace(createUserDto.Email) ||
                string.IsNullOrWhiteSpace(createUserDto.Password))
            {
                throw new ArgumentException("Username, Email, and Password are required for registration.");
            }

            // 2. Check for existing user by username or email
            var existingUserByUsername = await _unitOfWork.Users.GetByUsernameAsync(createUserDto.Username);
            if (existingUserByUsername != null)
            {
                throw new InvalidOperationException($"Username '{createUserDto.Username}' is already taken.");
            }

            var existingUserByEmail = await _unitOfWork.Users.GetByEmailAsync(createUserDto.Email);
            if (existingUserByEmail != null)
            {
                throw new InvalidOperationException($"Email '{createUserDto.Email}' is already registered.");
            }

            // 3. Hash the password
            // BCrypt.Net.BCrypt.HashPassword generates both hash and salt
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(createUserDto.Password);
            
            string passwordSalt = "Beneu life nga ame, demal hotel bula neex !";

            // 4. Map DTO to Entity and set system-controlled properties
            var user = _mapper.Map<User>(createUserDto);
            user.PasswordHash = passwordHash;
            user.PasswordSalt = passwordSalt; // Adjust based on your BCrypt usage/schema
            user.RegistrationDate = DateTime.UtcNow;

            // Ensure the user role is set correctly
            var userRoles = Enum.GetValues(typeof(UserRole)).Cast<UserRole>().ToList();
            if (!userRoles.Contains(user.UserRole))
            {
                user.UserRole = UserRole.Guest;
            }

            // Ensure client cannot set Admin role unless explicitly allowed by business logic
            if (createUserDto.UserRole == UserRole.Admin)
            {
                // Implement logic to prevent direct admin registration or require special approval
                // For now, we'll default it to Guest if client tries to register as Admin
                user.UserRole = UserRole.Guest;
                // Or throw new UnauthorizedAccessException("Cannot register as Admin directly.");
            }

            // 5. Add user to repository and complete unit of work
            await _unitOfWork.Users.AddAsync(user);
            await _unitOfWork.CompleteAsync();

            // 6. Generate email verification token and send verification email (if email service available)
            // Enqueue verification email for background delivery
            try
            {
                if (_emailQueue != null)
                {
                    var token = Guid.NewGuid().ToString("N");
                    user.EmailVerificationToken = token;
                    user.EmailVerificationTokenExpiresAt = DateTime.UtcNow.AddHours(24);

                    await _unitOfWork.Users.UpdateAsync(user);
                    await _unitOfWork.CompleteAsync();

                    var baseUrl = _configuration["App:VerificationBaseUrl"] ?? "https://localhost:5001";
                    var verifyLink = $"{baseUrl.TrimEnd('/')}/api/users/verify?token={token}";
                    var subject = "Verify your TripAdvisorApp account";
                    var htmlBody = $"<p>Bonjour {user.FirstName},</p><p>Merci pour votre inscription. Cliquez sur le lien suivant pour vérifier votre adresse e-mail:</p><p><a href=\"{verifyLink}\">Vérifier mon email</a></p><p>Ce lien expirera dans 24 heures.</p>";

                    var message = new TripAdvisorApp.Application.DTOs.EmailMessageDto
                    {
                        To = user.Email,
                        Subject = subject,
                        HtmlBody = htmlBody,
                        From = _configuration["Smtp:From"] ?? null
                    };

                    await _emailQueue.EnqueueAsync(message);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to enqueue verification email to {Email}", user.Email);
            }

            // 6. Map the created entity back to DTO for response
            return _mapper.Map<UserDto>(user);
        }

        public async Task<bool> VerifyEmailAsync(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return false;

            var user = await _unitOfWork.Users.GetByEmailVerificationTokenAsync(token);
            if (user == null) return false;

            if (user.EmailVerificationTokenExpiresAt == null || user.EmailVerificationTokenExpiresAt < DateTime.UtcNow)
            {
                return false; // token expired
            }

            user.EmailConfirmed = true;
            user.EmailVerificationToken = null;
            user.EmailVerificationTokenExpiresAt = null;

            await _unitOfWork.Users.UpdateAsync(user);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<UserDto> RegisterAdminUserAsync(CreateAdminUserDto createAdminUserDto)
        {
            _logger.LogInformation("Registering new admin user with username: {Username}", createAdminUserDto.Username);
            // 1. Validate input
            if (string.IsNullOrWhiteSpace(createAdminUserDto.Username) ||
                string.IsNullOrWhiteSpace(createAdminUserDto.Email) ||
                string.IsNullOrWhiteSpace(createAdminUserDto.Password))
            {
                throw new ArgumentException("Username, Email, and Password are required for registration.");
            }

            // 2. Check for existing user by username or email
            var existingUserByUsername = await _unitOfWork.Users.GetByUsernameAsync(createAdminUserDto.Username);
            if (existingUserByUsername != null)
            {
                throw new InvalidOperationException($"Username '{createAdminUserDto.Username}' is already taken.");
            }

            var existingUserByEmail = await _unitOfWork.Users.GetByEmailAsync(createAdminUserDto.Email);
            if (existingUserByEmail != null)
            {
                throw new InvalidOperationException($"Email '{createAdminUserDto.Email}' is already registered.");
            }

            // 3. Hash the password
            // BCrypt.Net.BCrypt.HashPassword generates both hash and salt
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(createAdminUserDto.Password);

            string passwordSalt = "Beneu life nga ame, demal hotel bula neex !";

            // 4. Map DTO to Entity and set system-controlled properties
            var user = _mapper.Map<User>(createAdminUserDto);
            user.PasswordHash = passwordHash;
            user.PasswordSalt = passwordSalt; // Adjust based on your BCrypt usage/schema
            user.RegistrationDate = DateTime.UtcNow;

            // Ensure the user role is set correctly
            var userRoles = Enum.GetValues(typeof(UserRole)).Cast<UserRole>().ToList();
            if (!userRoles.Contains(user.UserRole))
            {
                user.UserRole = UserRole.Admin;
            }

            // Ensure client is set to Admin role unless explicitly allowed by business logic
            if (createAdminUserDto.UserRole != UserRole.Admin)
            {
                user.UserRole = UserRole.Admin;
            }

            // 5. Add user to repository and complete unit of work
            await _unitOfWork.Users.AddAsync(user);
            await _unitOfWork.CompleteAsync();

            // 6. Map the created entity back to DTO for response
            return _mapper.Map<UserDto>(user);
        }

        public async Task<AuthResponseDto?> LoginAsync(LoginDto loginDto)
        {
            if (string.IsNullOrWhiteSpace(loginDto.UsernameOrEmail) ||
                string.IsNullOrWhiteSpace(loginDto.Password))
            {
                throw new ArgumentException("Username/Email and Password are required for login.");
            }

            User? user = null;
            // Try to find user by username first
            user = await _unitOfWork.Users.GetByUsernameAsync(loginDto.UsernameOrEmail);

            // If not found by username, try by email
            if (user == null)
            {
                user = await _unitOfWork.Users.GetByEmailAsync(loginDto.UsernameOrEmail);
            }

            if (user == null)
            {
                // User not found
                return null;
            }

            // Verify password using BCrypt
            bool isPasswordValid = BCrypt.Net.BCrypt.Verify(loginDto.Password, user.PasswordHash);

            if (!isPasswordValid)
            {
                // Invalid password
                return null;
            }

            // Block login if email not confirmed
            if (!user.EmailConfirmed)
            {
                _logger.LogWarning("Login attempt for unconfirmed email: {Email}", user.Email);
                return null; // Controller will return Unauthorized
            }

            // Authentication successful. Generate token (Phase 2)
            // For now, we'll return a dummy token.
            var userDto = _mapper.Map<UserDto>(user);
            return new AuthResponseDto
            {
                User = userDto,
                Token = GenerateJwtToken(user) // Implement JWT generation logic in GenerateJwtToken method
            };
        }

        public async Task<bool> ResendVerificationEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;

            var user = await _unitOfWork.Users.GetByEmailAsync(email);
            if (user == null) return false;
            if (user.EmailConfirmed) return false; // nothing to do

            // generate new token
            var token = Guid.NewGuid().ToString("N");
            user.EmailVerificationToken = token;
            user.EmailVerificationTokenExpiresAt = DateTime.UtcNow.AddHours(24);

            await _unitOfWork.Users.UpdateAsync(user);
            await _unitOfWork.CompleteAsync();

            if (_emailQueue != null)
            {
                try
                {
                    var baseUrl = _configuration["App:VerificationBaseUrl"] ?? "https://localhost:5001";
                    var verifyLink = $"{baseUrl.TrimEnd('/')}/api/users/verify?token={token}";
                    var subject = "Verify your TripAdvisorApp account";
                    var htmlBody = $"<p>Bonjour {user.FirstName},</p><p>Veuillez vérifier votre adresse e-mail en cliquant sur ce lien:</p><p><a href=\"{verifyLink}\">Vérifier mon email</a></p>";

                    var message = new TripAdvisorApp.Application.DTOs.EmailMessageDto
                    {
                        To = user.Email,
                        Subject = subject,
                        HtmlBody = htmlBody,
                        From = _configuration["Smtp:From"] ?? null
                    };

                    await _emailQueue.EnqueueAsync(message);
                }
                catch (System.Exception ex)
                {
                    _logger.LogError(ex, "Failed to enqueue verification email to {Email}", user.Email);
                }
            }

            return true;
        }

        public async Task<UserDto?> GetUserByIdAsync(int id)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(id);
            return user == null ? null : _mapper.Map<UserDto>(user);
        }

        public async Task<UserDto?> GetUserByUsernameAsync(string username)
        {
            var user = await _unitOfWork.Users.GetByUsernameAsync(username);
            return user == null ? null : _mapper.Map<UserDto>(user);
        }

        public async Task<IEnumerable<UserDto>> GetAllUsersAsync()
        {
            var users = await _unitOfWork.Users.GetAllAsync();
            return _mapper.Map<IEnumerable<UserDto>>(users);
        }

        public async Task UpdateUserAsync(UpdateUserDto updateUserDto)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(updateUserDto.IdUser);
            if (user == null)
            {
                throw new KeyNotFoundException($"User with ID {updateUserDto.IdUser} not found.");
            }

            // Check if username or email is being changed to an already existing one (excluding current user)
            if (user.Username != updateUserDto.Username)
            {
                var existingUserByUsername = await _unitOfWork.Users.GetByUsernameAsync(updateUserDto.Username);
                if (existingUserByUsername != null && existingUserByUsername.IdUser != updateUserDto.IdUser)
                {
                    throw new InvalidOperationException($"Username '{updateUserDto.Username}' is already taken by another user.");
                }
            }

            if (user.Email != updateUserDto.Email)
            {
                var existingUserByEmail = await _unitOfWork.Users.GetByEmailAsync(updateUserDto.Email);
                if (existingUserByEmail != null && existingUserByEmail.IdUser != updateUserDto.IdUser)
                {
                    throw new InvalidOperationException($"Email '{updateUserDto.Email}' is already registered by another user.");
                }
            }

            // Map DTO to entity. AutoMapper will handle most properties.
            // Ensure sensitive fields like password hash/salt are NOT mapped here.
            _mapper.Map(updateUserDto, user);

            // Business logic for role change (e.g., only admin can change roles)
            // For simplicity, we'll allow it for now, but in a real app, this needs careful thought.
            // if (user.UserRole != updateUserDto.UserRole && currentUserRole != UserRole.Admin) { /* throw error */ }

            await _unitOfWork.Users.UpdateAsync(user);
            await _unitOfWork.CompleteAsync();
        }

        public async Task DeleteUserAsync(int id)
        {
            // In a real application, consider a "soft delete" (e.g., setting an IsActive flag)
            // instead of a hard delete, especially for users with associated data (Biens, Annonces, Reservations).
            var user = await _unitOfWork.Users.GetByIdAsync(id);
            if (user == null)
            {
                throw new KeyNotFoundException($"User with ID {id} not found.");
            }

            await _unitOfWork.Users.DeleteAsync(id);
            await _unitOfWork.CompleteAsync();
        }

        public async Task<bool> IsUserInRoleAsync(int userId, UserRole role)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            return user != null && user.UserRole == role;
        }

        private string GenerateJwtToken(User user)
        {
            var jwtSettings = _configuration.GetSection("Jwt");
            var key = Encoding.ASCII.GetBytes(jwtSettings["Key"] ?? throw new InvalidOperationException("JWT Key not configured."));
            var issuer = jwtSettings["Issuer"] ?? throw new InvalidOperationException("JWT Issuer not configured.");
            var audience = jwtSettings["Audience"] ?? throw new InvalidOperationException("JWT Audience not configured.");
            var tokenExpirationMinutes = Convert.ToDouble(jwtSettings["TokenExpirationMinutes"] ?? "60");

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.IdUser.ToString()), // Unique identifier for the user
                new(ClaimTypes.Name, user.Username), // Username
                new(ClaimTypes.Email, user.Email), // Email
                new(ClaimTypes.Role, user.UserRole.ToString()) // User's role
            };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddMinutes(tokenExpirationMinutes),
                Issuer = issuer,
                Audience = audience,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }
    }
}
