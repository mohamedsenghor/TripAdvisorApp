using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TripAdvisorApp.Application.DTOs;
using TripAdvisorApp.Application.Services;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")] // Base route: /api/users
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly ILogger<UsersController> _logger;

        public UsersController(IUserService userService, ILogger<UsersController> logger)
        {
            _userService = userService;
            _logger = logger;
        }

        /// <summary>
        /// Verifies a user's email using a token sent by email.
        /// </summary>
        /// <param name="token">Verification token</param>
        /// <returns>200 OK if verified, 400/404 otherwise</returns>
        [HttpGet("verify")]
        [AllowAnonymous]
        public async Task<ActionResult> VerifyEmail([FromQuery] string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return BadRequest(new { message = "Token is required." });

            try
            {
                var result = await _userService.VerifyEmailAsync(token);
                if (!result) return NotFound(new { message = "Invalid or expired token." });
                return Ok(new { message = "Email verified successfully." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying email token");
                return StatusCode(500, new { message = "An error occurred while verifying email." });
            }
        }

        /// <summary>
        /// Registers a new user (Guest or Host).
        /// </summary>
        /// <param name="createUserDto">User registration details.</param>
        /// <returns>The registered user's DTO.</returns>
        [HttpPost("register")] // Route: /api/users/register
        [ProducesResponseType(typeof(UserDto), 201)] // Created
        [ProducesResponseType(400)] // Bad Request
        [ProducesResponseType(409)] // Conflict (e.g., username/email taken)
        [AllowAnonymous]
        public async Task<ActionResult<UserDto>> Register([FromBody] CreateUserDto createUserDto)
        {
            _logger.LogInformation("Attempting to register new user: {Username}", createUserDto.Username);
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("User registration failed due to invalid model state for user: {Username}", createUserDto.Username);
                return BadRequest(ModelState);
            }

            try
            {
                var registeredUser = await _userService.RegisterUserAsync(createUserDto);
                _logger.LogInformation("User registered successfully: {Username} (ID: {UserId})", registeredUser.Username, registeredUser.IdUser);
                // Return 201 Created status with the location of the new resource
                return CreatedAtAction(nameof(GetUserById), new { id = registeredUser.IdUser }, registeredUser);
            }
            catch (ArgumentException ex)
            {
                _logger.LogError(ex, "Argument error during user registration for {Username}: {Message}", createUserDto.Username, ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                // Conflict, e.g., username or email already taken
                _logger.LogWarning(ex, "Conflict during user registration for {Username}: {Message}", createUserDto.Username, ex.Message);
                return Conflict(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                // Catch any other unexpected errors
                _logger.LogCritical(ex, "An unexpected critical error occurred during user registration for {Username}.", createUserDto.Username);
                _logger.LogError(ex, "Exception details: {Message}", ex.Message);
                return StatusCode(500, new { message = "An unexpected error occurred during registration.", details = ex.Message });
            }
        }

        /// <summary>
        /// Resend email verification link to user email.
        /// </summary>
        /// <param name="request">Contains the user's email.</param>
        [HttpPost("resend-verification")]
        [AllowAnonymous]
        public async Task<ActionResult> ResendVerification([FromBody] TripAdvisorApp.Application.DTOs.ResendVerificationRequestDto request)
        {
            if (string.IsNullOrWhiteSpace(request?.Email)) return BadRequest(new { message = "Email is required." });

            try
            {
                var result = await _userService.ResendVerificationEmailAsync(request.Email);
                if (!result) return NotFound(new { message = "Email not found or already verified." });
                return Ok(new { message = "Verification email sent if the address exists." });
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Error resending verification email");
                return StatusCode(500, new { message = "An error occurred while resending verification email." });
            }
        }

        /// <summary>
        /// Authenticates a user and returns an authentication token.
        /// </summary>
        /// <param name="loginDto">User login credentials.</param>
        /// <returns>Authentication response with user details and token.</returns>
        [HttpPost("login")] // Route: /api/users/login
        [ProducesResponseType(typeof(AuthResponseDto), 200)] // OK
        [ProducesResponseType(400)] // Bad Request
        [ProducesResponseType(401)] // Unauthorized
        [AllowAnonymous]
        public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginDto loginDto)
        {
            _logger.LogInformation("Attempting login for user: {UsernameOrEmail}", loginDto.UsernameOrEmail);
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Login failed due to invalid model state for user: {UsernameOrEmail}", loginDto.UsernameOrEmail);
                return BadRequest(ModelState);
            }

            try
            {
                var authResponse = await _userService.LoginAsync(loginDto);
                if (authResponse == null)
                {
                    _logger.LogWarning("Login failed: Invalid credentials for user {UsernameOrEmail}", loginDto.UsernameOrEmail);
                    return Unauthorized(new { message = "Invalid username/email or password." });
                }
                _logger.LogInformation("User {Username} (ID: {UserId}) logged in successfully.", authResponse.User.Username, authResponse.User.IdUser);
                return Ok(authResponse);
            }
            catch (ArgumentException ex)
            {
                _logger.LogError(ex, "Argument error during user login for {UsernameOrEmail}: {Message}", loginDto.UsernameOrEmail, ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "An unexpected critical error occurred during user login for {UsernameOrEmail}.", loginDto.UsernameOrEmail);
                return StatusCode(500, new { message = "An unexpected error occurred during login.", details = ex.Message });
            }
        }

        /// <summary>
        /// Gets a user's profile by ID.
        /// (Will require authorization in Phase 2)
        /// </summary>
        /// <param name="id">The ID of the user.</param>
        /// <returns>The user's DTO.</returns>
        [HttpGet("{id}")] // Route: /api/users/{id}
        [Authorize]
        [ProducesResponseType(typeof(UserDto), 200)] // OK
        [ProducesResponseType(404)] // Not Found
        public async Task<ActionResult<UserDto>> GetUserById(int id)
        {
            // Get the ID of the currently authenticated user from the token claims
            var currentUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (currentUserIdClaim == null || !int.TryParse(currentUserIdClaim.Value, out int currentUserId))
            {
                return Unauthorized("User ID not found in token");
            }

            if (currentUserId != id && !User.IsInRole(UserRole.Admin.ToString()))
            {
                return Forbid("You do not have permission to access another user's profile.");
            }

            var user = await _userService.GetUserByIdAsync(id);
            if (user == null)
            {
                return NotFound($"User with ID {id} not found.");
            }
            return Ok(user);
        }

        /// <summary>
        /// Gets all users. (Admin-only access)
        /// </summary>
        /// <returns>A list of user DTOs.</returns>
        [HttpGet] // Route: /api/users
        [Authorize(Roles = nameof(UserRole.Admin))]
        [ProducesResponseType(typeof(IEnumerable<UserDto>), 200)] // OK
        public async Task<ActionResult<IEnumerable<UserDto>>> GetAllUsers()
        {
            var users = await _userService.GetAllUsersAsync();
            return Ok(users);
        }

        /// <summary>
        /// Updates a user's profile.
        /// (Will require authorization in Phase 2)
        /// </summary>
        /// <param name="id">The ID of the user to update.</param>
        /// <param name="updateUserDto">The updated user details.</param>
        /// <returns>No content if successful.</returns>
        [HttpPut("{id}")] // Route: /api/users/{id}
        [Authorize]
        [ProducesResponseType(204)] // No Content
        [ProducesResponseType(400)] // Bad Request
        [ProducesResponseType(404)] // Not Found
        [ProducesResponseType(409)] // Conflict
        public async Task<ActionResult> UpdateUser(int id, [FromBody] UpdateUserDto updateUserDto)
        {
            var currentUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);

            
            if (currentUserIdClaim == null || !int.TryParse(currentUserIdClaim.Value, out int currentUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            if (currentUserId != id && !User.IsInRole(UserRole.Admin.ToString()))
            {
                return Forbid("You do not have permission to update another user's profile.");
            }

            if (id != updateUserDto.IdUser)
            {
                return BadRequest("User ID in URL does not match ID in request body.");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                await _userService.UpdateUserAsync(updateUserDto);
                return NoContent(); // 204 No Content for successful update with no response body
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred during user update.", details = ex.Message });
            }
        }

        /// <summary>
        /// Deletes a user. (Consider soft delete in real applications. Will require authorization.)
        /// </summary>
        /// <param name="id">The ID of the user to delete.</param>
        /// <returns>No content if successful.</returns>
        [HttpDelete("{id}")] // Route: /api/users/{id}
        [Authorize(Roles = nameof(UserRole.Admin))]
        [ProducesResponseType(204)] // No Content
        [ProducesResponseType(404)] // Not Found
        public async Task<ActionResult> DeleteUser(int id)
        {
            try
            {
                await _userService.DeleteUserAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred during user deletion.", details = ex.Message });
            }
        }

        /// <summary>
        /// Registers a new user (Guest or Host).
        /// </summary>
        /// <param name="createAdminUserDto">User registration details.</param>
        /// <returns>The registered user's DTO.</returns>
        [HttpPost("/admin/register")] // Route: /api/users/admin/register
        [ProducesResponseType(typeof(UserDto), 201)] // Created
        [ProducesResponseType(400)] // Bad Request
        [ProducesResponseType(409)] // Conflict (e.g., username/email taken)
        [Authorize(Roles = nameof(UserRole.Admin))]
        public async Task<ActionResult> RegisterAdmin(CreateAdminUserDto createAdminUserDto)
        {
            _logger.LogInformation("Attempting to register new admin user: {Username}", createAdminUserDto.Username);
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("User registration failed due to invalid model state for user: {Username}", createAdminUserDto.Username);
                return BadRequest(ModelState);
            }

            try
            {
                var registeredUser = await _userService.RegisterAdminUserAsync(createAdminUserDto);
                _logger.LogInformation("User registered successfully: {Username} (ID: {UserId})", registeredUser.Username, registeredUser.IdUser);
                // Return 201 Created status with the location of the new resource
                return CreatedAtAction(nameof(GetUserById), new { id = registeredUser.IdUser }, registeredUser);
            }
            catch (ArgumentException ex)
            {
                _logger.LogError(ex, "Argument error during user registration for {Username}: {Message}", createAdminUserDto.Username, ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                // Conflict, e.g., username or email already taken
                _logger.LogWarning(ex, "Conflict during user registration for {Username}: {Message}", createAdminUserDto.Username, ex.Message);
                return Conflict(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                // Catch any other unexpected errors
                _logger.LogCritical(ex, "An unexpected critical error occurred during user registration for {Username}.", createAdminUserDto.Username);
                _logger.LogError(ex, "Exception details: {Message}", ex.Message);
                return StatusCode(500, new { message = "An unexpected error occurred during registration.", details = ex.Message });
            }
        }
    }
}
